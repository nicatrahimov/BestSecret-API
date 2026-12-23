namespace BestSecret.Api.Features.Import;

internal interface IImportFile
{
    Task<ImportInput> ReadAsync(string path, CancellationToken cancellationToken);

    Task<string> WriteReportAsync(string path, ImportReport report, CancellationToken cancellationToken);
}
