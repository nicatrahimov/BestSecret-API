using System.Collections.Immutable;
using Dapper;
using BestSecret.Sql.Queries;
using Npgsql;

namespace BestSecret.Sql.Implementation.Queries;

internal sealed class BestSecretQuery<T>(NpgsqlDataSource dataSource) : IBestSecretQuery<T>
{
    public async Task<ImmutableList<T>> QueryAsync(string sql, object? parameters = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using var connection = await dataSource.OpenConnectionAsync();
        var results = await connection.QueryAsync<T>(sql, parameters);

        return results.ToImmutableList();
    }
}
