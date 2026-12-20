using System.Text.Json;
using BestSecret.Api.DevSeed.Entries;
using BestSecret.Audiences.Queries;
using BestSecret.Categories.Commands;
using BestSecret.Products.Commands;
using BestSecret.Sql.Queries;

namespace BestSecret.Api.DevSeed;

/// <summary>
/// Fills an empty database with the POC catalog (<c>dev-catalog.json</c>, the catalog import format) on start-up.
/// Registered only in Development, after the migration service. Images are ignored here.
/// </summary>
internal sealed class DevCatalogSeeder(IServiceScopeFactory scopeFactory) : IHostedService
{
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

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
        var catalog = await JsonSerializer.DeserializeAsync<CatalogFile>(stream, _jsonOptions, cancellationToken)
                      ?? throw new InvalidOperationException("dev-catalog.json is empty");

        var mapper = services.GetRequiredService<IDevCatalogMapper>();
        var createCategory = services.GetRequiredService<ICreateCategoryCommand>();
        var categoryIds = new Dictionary<string, Guid>();
        // Parents are listed before their children in the file.
        for (var i = 0; i < catalog.Categories.Count; i++)
        {
            var category = catalog.Categories[i];
            categoryIds[category.Key] = await createCategory.ExecuteAsync(mapper.ToCategory(category, i, categoryIds));
        }

        var audiences = (await services.GetRequiredService<IGetAudiencesQuery>().QueryAsync())
            .ToDictionary(a => a.Code, a => a.Id);

        var saveProduct = services.GetRequiredService<ISaveProductCommand>();
        for (var i = 0; i < catalog.Products.Count; i++)
        {
            await saveProduct.ExecuteAsync(null, mapper.ToProduct(catalog.Products[i], i, categoryIds, audiences));
        }
    }
}
