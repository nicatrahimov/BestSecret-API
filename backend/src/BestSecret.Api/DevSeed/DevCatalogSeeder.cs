using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Audiences.Queries;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Models;
using BestSecret.Products.Commands;
using BestSecret.Products.Models;
using BestSecret.Sql.Queries;

namespace BestSecret.Api.DevSeed;

/// <summary>
/// Fills an empty database with the POC catalog (<c>dev-catalog.json</c>, the catalog import format) on start-up.
/// Registered only in Development, after the migration service. Images are ignored here.
/// </summary>
internal sealed class DevCatalogSeeder(IServiceScopeFactory scopeFactory) : IHostedService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public Task StartAsync(CancellationToken cancellationToken) => SeedAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Seeds the POC catalog; does nothing when <c>products</c> already has rows.</summary>
    internal async Task SeedAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;

        var existing = await services.GetRequiredService<IBestSecretSingleOrDefaultQuery<long>>()
            .QueryAsync("SELECT count(*) FROM products");
        if (existing > 0)
        {
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "DevSeed", "dev-catalog.json");
        await using var stream = File.OpenRead(path);
        var catalog = await JsonSerializer.DeserializeAsync<CatalogFile>(stream, JsonOptions, cancellationToken)
                      ?? throw new InvalidOperationException("dev-catalog.json is empty");

        var createCategory = services.GetRequiredService<ICreateCategoryCommand>();
        var categoryIds = new Dictionary<string, Guid>();
        var sortOrder = 0;
        // Parents are listed before their children in the file.
        foreach (var category in catalog.Categories)
        {
            var parentId = category.ParentKey is null ? (Guid?)null : categoryIds[category.ParentKey];
            categoryIds[category.Key] = await createCategory.ExecuteAsync(
                new CreateCategoryModel(parentId, category.NameAz, category.NameEn, ++sortOrder, true));
        }

        var audiences = (await services.GetRequiredService<IGetAudiencesQuery>().QueryAsync())
            .ToDictionary(a => a.Code, a => a.Id);

        var saveProduct = services.GetRequiredService<ISaveProductCommand>();
        sortOrder = 0;
        foreach (var product in catalog.Products)
        {
            var model = new SaveProductModel(
                product.Brand, product.NameAz, product.NameEn, null, null,
                product.DescriptionAz, product.DescriptionEn,
                product.IsActive, product.IsFeatured, product.IsBestSeller, product.IsNew,
                ++sortOrder, product.ExternalRef,
                [.. product.CategoryKeys.Select(key => categoryIds[key])],
                [.. product.AudienceCodes.Select(code => audiences[code])],
                [.. product.Variants.Select(v => new SaveVariantModel(
                    null, v.Volume, v.ColorAz, v.ColorEn, v.ColorCode, v.ColorHex,
                    v.Price, v.SalePrice, v.InStock, v.IsDefault))]);

            await saveProduct.ExecuteAsync(null, model);
        }
    }

    private sealed record CatalogFile(ImmutableList<CategoryEntry> Categories, ImmutableList<ProductEntry> Products);

    private sealed record CategoryEntry(string Key, string? ParentKey, string NameAz, string NameEn);

    private sealed record ProductEntry(
        string ExternalRef, string Brand, string NameAz, string NameEn, string? DescriptionAz, string? DescriptionEn,
        bool IsActive, bool IsFeatured, bool IsBestSeller, bool IsNew,
        ImmutableList<string> CategoryKeys, ImmutableList<string> AudienceCodes, ImmutableList<string> ImageUrls,
        ImmutableList<VariantEntry> Variants);

    private sealed record VariantEntry(
        string? Volume, string? ColorAz, string? ColorEn, string? ColorCode, string? ColorHex,
        decimal Price, decimal? SalePrice, bool InStock, bool IsDefault);
}
