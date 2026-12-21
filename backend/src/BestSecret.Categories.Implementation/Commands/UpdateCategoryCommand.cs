using BestSecret.Logging;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Categories.Implementation.Validators;
using BestSecret.Categories.Models;
using BestSecret.Products.Commands;
using BestSecret.Sql.Transactions;

namespace BestSecret.Categories.Implementation.Commands;

internal sealed class UpdateCategoryCommand(
    IBestSecretTransactionFactory transactionFactory,
    IUpdateCategoryValidator validator,
    IRebuildProductSearchTextCommand rebuildSearchText,
    IBestSecretLogger logger) : IUpdateCategoryCommand
{
    private const string DepthMessage = "Categories can be at most two levels deep.";

    private const string CurrentSql = """
        SELECT c.parent_id AS "ParentId",
               c.name_az AS "NameAz",
               c.name_en AS "NameEn"
        FROM categories c
        WHERE c.id = @id
        FOR UPDATE
        """;

    private const string ParentSql = """
        SELECT c.parent_id AS "ParentId"
        FROM categories c
        WHERE c.id = @parentId
        """;

    private const string HasChildrenSql = """
        SELECT EXISTS (SELECT 1 FROM categories c WHERE c.parent_id = @id)
        """;

    private const string TakenSlugsSql = """
        SELECT c.slug_az AS "SlugAz", c.slug_en AS "SlugEn"
        FROM categories c
        WHERE c.id <> @id
          AND (c.slug_az IN (@slugAz, @slugEn) OR c.slug_en IN (@slugAz, @slugEn))
        """;

    private const string NextSortOrderSql = """
        SELECT COALESCE(MAX(c.sort_order) + 1, 0)
        FROM categories c
        WHERE c.parent_id IS NOT DISTINCT FROM @parentId::uuid
        """;

    private const string UpdateSql = """
        UPDATE categories
        SET parent_id = @parentId,
            sort_order = COALESCE(@sortOrder::int, sort_order),
            name_az = @nameAz,
            name_en = @nameEn,
            slug_az = @slugAz,
            slug_en = @slugEn,
            is_active = @isActive,
            updated_at = now()
        WHERE id = @id
        """;

    public async Task ExecuteAsync(Guid categoryId, UpdateCategoryModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var searchTextChanged = await UpdateRowAsync(categoryId, model);
        if (searchTextChanged)
        {
            try
            {
                await rebuildSearchText.ExecuteAsync(categoryId);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Retry search rebuild for category {CategoryId}.", categoryId);
            }
        }
    }

    private async Task<bool> UpdateRowAsync(Guid categoryId, UpdateCategoryModel model)
    {
        var transaction = await transactionFactory.BeginAsync();
        try
        {
            await transaction.LockCatalogAsync();

            var current = await transaction.QuerySingleOrDefaultAsync<CurrentCategoryRow>(CurrentSql, new { id = categoryId })
                ?? throw new CategoryNotFoundException(categoryId);

            var errors = validator.Validate(model);
            await ValidateSlugsAsync(transaction, errors, categoryId, model);
            await ValidateParentAsync(transaction, errors, categoryId, model.ParentId);

            if (errors.Count > 0)
            {
                throw new CategoryValidationException(errors);
            }

            var nameAz = model.NameAz.Trim();
            var nameEn = model.NameEn.Trim();
            var parentChanged = model.ParentId != current.ParentId;
            var searchTextChanged = parentChanged || nameAz != current.NameAz || nameEn != current.NameEn;

            // A moved category goes after its new siblings; an unmoved one keeps its position.
            int? sortOrder = parentChanged
                ? await transaction.QuerySingleOrDefaultAsync<int>(NextSortOrderSql, new { parentId = model.ParentId })
                : null;

            await transaction.ExecuteAsync(UpdateSql, new
            {
                id = categoryId,
                parentId = model.ParentId,
                sortOrder,
                nameAz,
                nameEn,
                slugAz = model.SlugAz,
                slugEn = model.SlugEn,
                isActive = model.IsActive
            });
            await transaction.CommitAsync();
            return searchTextChanged;
        }
        finally
        {
            try
            {
                await transaction.DisposeAsync();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not dispose update transaction for category {CategoryId}.", categoryId);
            }
        }
    }

    private async Task ValidateSlugsAsync(
        IBestSecretTransaction transaction, Dictionary<string, string[]> errors, Guid categoryId, UpdateCategoryModel model)
    {
        if (errors.ContainsKey("slugAz") || errors.ContainsKey("slugEn"))
        {
            return;
        }

        // Category lookups match slug_az OR slug_en, so a slug must be free in both columns.
        var taken = await transaction.QueryAsync<SlugRow>(
            TakenSlugsSql, new { id = categoryId, slugAz = model.SlugAz, slugEn = model.SlugEn });
        var takenSlugs = taken.SelectMany(t => new[] { t.SlugAz, t.SlugEn }).ToHashSet();

        if (takenSlugs.Contains(model.SlugAz))
        {
            errors["slugAz"] = ["This slug is already used."];
        }

        if (takenSlugs.Contains(model.SlugEn))
        {
            errors["slugEn"] = ["This slug is already used."];
        }
    }

    private async Task ValidateParentAsync(
        IBestSecretTransaction transaction, Dictionary<string, string[]> errors, Guid categoryId, Guid? parentId)
    {
        if (parentId is not { } newParentId)
        {
            return;
        }

        var parent = await transaction.QuerySingleOrDefaultAsync<ParentRow>(ParentSql, new { parentId = newParentId });
        if (parent is null)
        {
            errors["parentId"] = ["Parent category does not exist."];
        }
        else if (newParentId == categoryId || parent.ParentId is not null)
        {
            // Itself, its own child (whose parent is this category) or a subcategory: all would make a third level.
            errors["parentId"] = [DepthMessage];
        }
        else if (await transaction.QuerySingleOrDefaultAsync<bool>(HasChildrenSql, new { id = categoryId }))
        {
            errors["parentId"] = ["A category with subcategories cannot become a subcategory."];
        }
    }
}
