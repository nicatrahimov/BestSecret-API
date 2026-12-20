using BestSecret.Sql.Migrations;

namespace BestSecret.Api.HostedServices;

/// <summary>Applies database migrations on start-up. A failure stops the host before it serves requests.</summary>
internal sealed class DatabaseMigrationHostedService(IDatabaseMigrator migrator) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        migrator.Migrate();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
