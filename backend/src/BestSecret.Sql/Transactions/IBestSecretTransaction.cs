using System.Collections.Immutable;

namespace BestSecret.Sql.Transactions;

/// <summary>One open connection and transaction. Disposing without <see cref="CommitAsync"/> rolls back.</summary>
public interface IBestSecretTransaction : IAsyncDisposable
{
    Task<ImmutableList<T>> QueryAsync<T>(string sql, object? p = null);

    Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? p = null);

    Task<int> ExecuteAsync(string sql, object? p = null);

    Task LockCatalogAsync();

    Task CommitAsync();
}
