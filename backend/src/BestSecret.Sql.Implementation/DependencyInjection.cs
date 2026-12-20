using BestSecret.Configuration;
using BestSecret.Sql.Commands;
using BestSecret.Sql.Implementation.Commands;
using BestSecret.Sql.Implementation.Migrations;
using BestSecret.Sql.Implementation.Queries;
using BestSecret.Sql.Implementation.Transactions;
using BestSecret.Sql.Migrations;
using BestSecret.Sql.Queries;
using BestSecret.Sql.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BestSecret.Sql.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretSql(this IServiceCollection services)
    {
        services.AddSingleton(sp =>
        {
            var connectionString = sp.GetRequiredService<IBestSecretConfiguration>().Global.Database.ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Database:ConnectionString is not configured");
            }

            return new NpgsqlDataSourceBuilder(connectionString).Build();
        });

        services.AddTransient(typeof(IBestSecretQuery<>), typeof(BestSecretQuery<>));
        services.AddTransient(typeof(IBestSecretSingleOrDefaultQuery<>), typeof(BestSecretSingleOrDefaultQuery<>));
        services.AddTransient<IBestSecretCommand, BestSecretCommand>();
        services.AddTransient<IBestSecretTransactionFactory, BestSecretTransactionFactory>();
        services.AddTransient<IDatabaseMigrator, DatabaseMigrator>();

        return services;
    }
}
