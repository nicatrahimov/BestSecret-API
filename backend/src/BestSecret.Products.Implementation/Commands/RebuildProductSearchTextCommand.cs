using System.Collections.Immutable;
using BestSecret.Products.Commands;
using BestSecret.Sql.Transactions;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class RebuildProductSearchTextCommand(
    IBestSecretTransactionFactory transactionFactory,
    IRebuildProductsSearchTextCommand rebuildProducts) : IRebuildProductSearchTextCommand
{
    private const string ProductIdsSql = """
        SELECT DISTINCT pc.product_id
        FROM product_categories pc
        WHERE pc.category_id = @categoryId
           OR pc.category_id IN (SELECT c.id FROM categories c WHERE c.parent_id = @categoryId)
        """;

    public async Task<int> ExecuteAsync(Guid categoryId)
    {
        var ids = await FindProductIdsAsync(categoryId);

        return await rebuildProducts.ExecuteAsync(ids);
    }

    private async Task<ImmutableList<Guid>> FindProductIdsAsync(Guid categoryId)
    {
        await using var transaction = await transactionFactory.BeginAsync();

        return await transaction.QueryAsync<Guid>(ProductIdsSql, new { categoryId });
    }
}
