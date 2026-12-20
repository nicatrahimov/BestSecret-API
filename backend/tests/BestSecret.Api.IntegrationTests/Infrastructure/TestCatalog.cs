using System.Collections.Immutable;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Models;
using BestSecret.Products.Commands;
using BestSecret.Products.Models;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Infrastructure;

/// <summary>Creates catalog test data through the real commands.</summary>
public sealed class TestCatalog(BestSecretApiFactory factory)
{
    public async Task<Guid> CategoryAsync(string nameEn, Guid? parentId = null, bool active = true)
    {
        return await WithCommandAsync<ICreateCategoryCommand, Guid>(
            command => command.ExecuteAsync(new CreateCategoryModel(parentId, nameEn, nameEn, null, active)));
    }

    public async Task<Guid> ProductAsync(
        string brand,
        string nameEn,
        Guid categoryId,
        string audienceCode = "women",
        decimal price = 100,
        decimal? sale = null,
        bool active = true,
        bool inStock = true,
        params SaveVariantModel[] extraVariants)
    {
        var audienceId = await AudienceIdAsync(audienceCode);
        var variants = ImmutableList.Create(new SaveVariantModel(null, "100 ml", null, null, null, null, price, sale, inStock, true))
            .AddRange(extraVariants);
        var model = new SaveProductModel(
            brand, nameEn, nameEn, null, null, null, null, active, false, false, false, 0, null,
            [categoryId], [audienceId], variants);

        return await SaveProductAsync(null, model);
    }

    /// <summary>Runs the real save command in its own scope.</summary>
    public async Task<Guid> SaveProductAsync(Guid? productId, SaveProductModel model)
    {
        return await WithCommandAsync<ISaveProductCommand, Guid>(command => command.ExecuteAsync(productId, model));
    }

    public async Task<Guid> AudienceIdAsync(string code)
    {
        EnsureHostStarted();
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT id FROM audiences WHERE code = @code", connection);
        command.Parameters.AddWithValue("code", code);

        return (Guid)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task<TResult> WithCommandAsync<TCommand, TResult>(Func<TCommand, Task<TResult>> action)
        where TCommand : notnull
    {
        EnsureHostStarted();
        using var scope = factory.Services.CreateScope();

        return await action(scope.ServiceProvider.GetRequiredService<TCommand>());
    }

    private void EnsureHostStarted()
    {
        // Accessing Services starts the host, which runs the migrations.
        _ = factory.Services;
    }
}
