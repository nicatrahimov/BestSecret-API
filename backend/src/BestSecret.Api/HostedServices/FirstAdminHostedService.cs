using BestSecret.Admins.Commands;
using BestSecret.Admins.Models;
using BestSecret.Configuration;

namespace BestSecret.Api.HostedServices;

/// <summary>Creates the first admin from configuration on start-up. Invalid credentials stop the host.</summary>
internal sealed class FirstAdminHostedService(
    IServiceScopeFactory scopeFactory,
    IBestSecretConfiguration configuration,
    ILogger<FirstAdminHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var command = scope.ServiceProvider.GetRequiredService<IEnsureFirstAdminCommand>();

        var admin = configuration.Global.Admin;
        var result = await command.ExecuteAsync(admin.Username, admin.Password);

        switch (result)
        {
            case FirstAdminResult.Created:
                logger.LogInformation("First admin user created from configuration.");
                break;
            case FirstAdminResult.MissingCredentials:
                logger.LogWarning("No admin users exist and Admin:Username/Admin:Password are not set.");
                break;
            case FirstAdminResult.AlreadyExists:
                break;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
