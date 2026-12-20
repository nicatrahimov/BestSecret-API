using BestSecret.Sql.Transactions;
using Npgsql;

namespace BestSecret.Sql.Implementation.Transactions;

internal sealed class BestSecretTransactionFactory(NpgsqlDataSource dataSource) : IBestSecretTransactionFactory
{
    public async Task<IBestSecretTransaction> BeginAsync()
    {
        var connection = await dataSource.OpenConnectionAsync();
        try
        {
            var transaction = await connection.BeginTransactionAsync();
            return new BestSecretTransaction(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
