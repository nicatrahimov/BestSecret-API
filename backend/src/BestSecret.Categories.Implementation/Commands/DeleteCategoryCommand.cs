using BestSecret.Logging;
using System.Collections.Immutable;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Products.Commands;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Categories.Implementation.Commands;

internal sealed class DeleteCategoryCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore,
    IRebuildProductsSearchTextCommand rebuildSearchText,
    IBestSecretLogger logger) : IDeleteCategoryCommand
{
    private const string CurrentSql = """
        SELECT c.parent_id AS "ParentId"
        FROM categories c
        WHERE c.id = @id
        FOR UPDATE
        """;

    // Collected before any change: the links of a deleted top-level category are gone afterwards.
    private const string ProductIdsSql = """
        SELECT DISTINCT pc.product_id
        FROM product_categories pc
        WHERE pc.category_id = @id
           OR pc.category_id IN (SELECT c.id FROM categories c WHERE c.parent_id = @id)
        """;

    private const string OnlyCategoryCountSql = """
        SELECT COUNT(*)::int
        FROM products p
        JOIN product_categories pc ON pc.product_id = p.id AND pc.category_id = @id
        WHERE p.is_active
          AND NOT EXISTS (
              SELECT 1 FROM product_categories other
              WHERE other.product_id = p.id AND other.category_id <> @id)
        """;

    private const string MoveLinksToParentSql = """
        INSERT INTO product_categories (product_id, category_id)
        SELECT pc.product_id, @parentId
        FROM product_categories pc
        WHERE pc.category_id = @id
        ON CONFLICT DO NOTHING
        """;

    private const string PromoteChildrenSql = """
        UPDATE categories
        SET parent_id = NULL,
            sort_order = (SELECT COALESCE(MAX(t.sort_order) + 1, 0) FROM categories t WHERE t.parent_id IS NULL AND t.id <> @id)
                         + ranked.position::int,
            updated_at = now()
        FROM (
            SELECT c.id, ROW_NUMBER() OVER (ORDER BY c.sort_order, c.id) - 1 AS position
            FROM categories c
            WHERE c.parent_id = @id
        ) ranked
        WHERE categories.id = ranked.id
        """;

    // The remaining links go with the row (ON DELETE CASCADE).
    private const string DeleteSql = "DELETE FROM categories WHERE id = @id";

    public async Task ExecuteAsync(Guid categoryId)
    {
        var productIds = await DeleteRowAsync(categoryId);

        // After the commit: a failure here leaves a stale search text or orphan files, never a half-deleted category.
        try
        {
            await rebuildSearchText.ExecuteAsync(productIds);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Retry rebuild for deleted category {CategoryId}, products {ProductIds}.", categoryId, productIds);
        }

        try
        {
            await imageStore.DeleteFolderAsync($"categories/{categoryId}");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Retry image cleanup for {Key}.", $"categories/{categoryId}");
        }
    }

    private async Task<ImmutableList<Guid>> DeleteRowAsync(Guid categoryId)
    {
        var transaction = await transactionFactory.BeginAsync();
        try
        {
            await transaction.LockCatalogAsync();

            var current = await transaction.QuerySingleOrDefaultAsync<ParentRow>(CurrentSql, new { id = categoryId })
                ?? throw new CategoryNotFoundException(categoryId);
            var productIds = await transaction.QueryAsync<Guid>(ProductIdsSql, new { id = categoryId });

            if (current.ParentId is { } parentId)
            {
                await transaction.ExecuteAsync(MoveLinksToParentSql, new { id = categoryId, parentId });
            }
            else
            {
                var count = await transaction.QuerySingleOrDefaultAsync<int>(OnlyCategoryCountSql, new { id = categoryId });
                if (count > 0)
                {
                    throw new CategoryConflictException(count);
                }

                await transaction.ExecuteAsync(PromoteChildrenSql, new { id = categoryId });
            }

            await transaction.ExecuteAsync(DeleteSql, new { id = categoryId });
            try
            {
                await transaction.CommitAsync();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Deletion commit outcome unknown for {Key}.", $"categories/{categoryId}");
                throw;
            }

            return productIds;
        }
        finally
        {
            try
            {
                await transaction.DisposeAsync();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not dispose transaction for {OwnerId}.", categoryId);
            }
        }
    }
}
