using BestSecret.Configuration;
using BestSecret.Sql.Migrations;
using DbUp;

namespace BestSecret.Sql.Implementation.Migrations;

internal sealed class DatabaseMigrator(IBestSecretConfiguration configuration) : IDatabaseMigrator
{
    public void Migrate()
    {
        var connectionString = configuration.Global.Database.ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Database:ConnectionString is not configured");
        }

        var result = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly)
            .WithTransactionPerScript()
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
        {
            throw new InvalidOperationException($"Database migration failed: {result.Error?.Message}", result.Error);
        }
    }
}
