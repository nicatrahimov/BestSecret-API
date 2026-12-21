using System.Collections.Immutable;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Sql.Transactions;

namespace BestSecret.Categories.Implementation.Commands;

internal sealed class ReorderCategoriesCommand(IBestSecretTransactionFactory transactionFactory) : IReorderCategoriesCommand
{
    private const string SiblingsSql = """
        SELECT c.id
        FROM categories c
        WHERE c.parent_id IS NOT DISTINCT FROM @parentId::uuid
        FOR UPDATE
        """;

    private const string UpdateSql = """
        UPDATE categories c
        SET sort_order = o.position - 1,
            updated_at = now()
        FROM unnest(@ids) WITH ORDINALITY AS o(id, position)
        WHERE c.id = o.id
        """;

    public async Task ExecuteAsync(Guid? parentId, ImmutableList<Guid> orderedIds)
    {
        ArgumentNullException.ThrowIfNull(orderedIds);

        await using var transaction = await transactionFactory.BeginAsync();
        await transaction.LockCatalogAsync();

        var siblings = await transaction.QueryAsync<Guid>(SiblingsSql, new { parentId });
        if (orderedIds.Count != siblings.Count || !orderedIds.ToHashSet().SetEquals(siblings))
        {
            throw new CategoryValidationException(new Dictionary<string, string[]>
            {
                ["orderedIds"] = ["The ids must be exactly the categories at this level, each once."]
            });
        }

        if (!orderedIds.IsEmpty)
        {
            await transaction.ExecuteAsync(UpdateSql, new { ids = orderedIds.ToArray() });
        }

        await transaction.CommitAsync();
    }
}
