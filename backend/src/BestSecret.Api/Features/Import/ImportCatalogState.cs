using BestSecret.Categories.Models;

namespace BestSecret.Api.Features.Import;

internal sealed record ImportCatalogState(
    Dictionary<string, AdminCategoryNodeModel> Categories,
    Dictionary<string, Guid> Audiences,
    Dictionary<string, ImportedProductReference> Products);
