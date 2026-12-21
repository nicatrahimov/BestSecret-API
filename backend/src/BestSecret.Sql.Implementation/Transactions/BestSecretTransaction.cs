using System.Collections.Immutable;
using BestSecret.Sql.Transactions;
using Dapper;
using Npgsql;

namespace BestSecret.Sql.Implementation.Transactions;

internal sealed class BestSecretTransaction(NpgsqlConnection connection, NpgsqlTransaction transaction)
    : IBestSecretTransaction
{
    public async Task<ImmutableList<T>> QueryAsync<T>(string sql, object? p = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        var results = await connection.QueryAsync<T>(sql, p, transaction);

        return results.ToImmutableList();
    }

    public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? p = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        return connection.QuerySingleOrDefaultAsync<T>(sql, p, transaction);
    }

    public Task<int> ExecuteAsync(string sql, object? p = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        return connection.ExecuteAsync(sql, p, transaction);
    }

    // Acquire before any catalog reads or row locks. Read committed gives the next statement
    // a fresh snapshot after waiting. Commit releases this lock before any follow-up rebuild.
    public Task LockCatalogAsync() => ExecuteAsync("SELECT pg_advisory_xact_lock(728201, 1)");

    public Task CommitAsync() => transaction.CommitAsync();

    public async ValueTask DisposeAsync()
    {
        // Disposing an uncommitted transaction rolls it back.
        try
        {
            await transaction.DisposeAsync();
        }
        finally
        {
            await connection.DisposeAsync();
        }
    }
}
