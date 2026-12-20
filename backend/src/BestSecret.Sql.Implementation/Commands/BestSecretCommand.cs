using Dapper;
using BestSecret.Sql.Commands;
using Npgsql;

namespace BestSecret.Sql.Implementation.Commands;

internal sealed class BestSecretCommand(NpgsqlDataSource dataSource) : IBestSecretCommand
{
    public async Task<int> ExecuteAsync(string sql, object? parameters = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        await using var connection = await dataSource.OpenConnectionAsync();

        return await connection.ExecuteAsync(sql, parameters);
    }
}
