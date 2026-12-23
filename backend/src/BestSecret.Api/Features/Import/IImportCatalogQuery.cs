namespace BestSecret.Api.Features.Import;

internal interface IImportCatalogQuery
{
    Task<ImportCatalogState> QueryAsync();
}
