using BestSecret.Audiences.Queries;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Api.Features.Import;

internal sealed class ImportCatalogQuery(
    IBestSecretSingleOrDefaultQuery<bool> schemaQuery,
    IBestSecretQuery<ImportedProductReference> productQuery,
    IGetAdminCategoryTreeQuery categoriesQuery,
    IGetAudiencesQuery audiencesQuery) : IImportCatalogQuery
{
    private const string HasSchemaSql = """SELECT to_regclass('products') IS NOT NULL""";

    // Looking through JSON also supports a dry run against a database that has not applied the import migration yet.
    private const string ImportedProductsSql = """
        SELECT p.id AS "Id", p.external_ref AS "ExternalRef", to_jsonb(p)->>'import_image_urls' AS "ImageUrlsJson"
        FROM products p
        WHERE p.external_ref IS NOT NULL
        """;

    public async Task<ImportCatalogState> QueryAsync()
    {
        if (!await schemaQuery.QueryAsync(HasSchemaSql))
        {
            return new ImportCatalogState([], new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase)
            {
                ["men"] = Guid.CreateVersion7(),
                ["women"] = Guid.CreateVersion7(),
                ["kids"] = Guid.CreateVersion7()
            }, []);
        }

        var categories = new Dictionary<string, AdminCategoryNodeModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in await categoriesQuery.QueryAsync())
        {
            AddSlugs(categories, root);
            foreach (var child in root.Children)
            {
                AddSlugs(categories, child);
            }
        }

        var audiences = (await audiencesQuery.QueryAsync()).ToDictionary(row => row.Code, row => row.Id, StringComparer.OrdinalIgnoreCase);
        var products = (await productQuery.QueryAsync(ImportedProductsSql)).ToDictionary(row => row.ExternalRef, StringComparer.Ordinal);
        return new ImportCatalogState(categories, audiences, products);
    }

    private void AddSlugs(Dictionary<string, AdminCategoryNodeModel> categories, AdminCategoryNodeModel item)
    {
        categories.TryAdd(item.SlugAz, item);
        categories.TryAdd(item.SlugEn, item);
    }
}
