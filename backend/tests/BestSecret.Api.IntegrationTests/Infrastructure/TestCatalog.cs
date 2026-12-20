using BestSecret.Categories.Commands;
using BestSecret.Categories.Models;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Api.IntegrationTests.Infrastructure;

/// <summary>Creates catalog test data through the real commands.</summary>
public sealed class TestCatalog(BestSecretApiFactory factory)
{
    public async Task<Guid> CategoryAsync(string nameEn, Guid? parentId = null, bool active = true)
    {
        EnsureHostStarted();
        using var scope = factory.Services.CreateScope();
        var command = scope.ServiceProvider.GetRequiredService<ICreateCategoryCommand>();

        return await command.ExecuteAsync(new CreateCategoryModel(parentId, nameEn, nameEn, 0, active));
    }

    private void EnsureHostStarted()
    {
        // Accessing Services starts the host, which runs the migrations.
        _ = factory.Services;
    }
}
