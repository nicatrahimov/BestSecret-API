namespace BestSecret.Api.Features.Import;

internal interface ICatalogImportCommand
{
    Task<ImportReport> ExecuteAsync(string path, bool dryRun, CancellationToken cancellationToken);
}
