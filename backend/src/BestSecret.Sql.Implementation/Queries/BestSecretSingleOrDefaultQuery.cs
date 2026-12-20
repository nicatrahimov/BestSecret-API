using Dapper;
using BestSecret.Sql.Queries;
using Npgsql;

namespace BestSecret.Sql.Implementation.Queries;

internal sealed class BestSecretSingleOrDefaultQuery<T>(NpgsqlDataSource dataSource) : IBestSecretSingleOrDefaultQuery<T>
{
    public async Task<T?> QueryAsync(string sql, object? parameters = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using var connection = await dataSource.OpenConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<T>(sql, parameters);
    }
}
