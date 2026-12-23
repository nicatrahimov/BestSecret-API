namespace BestSecret.Api.Features.Import;

internal interface IImportImageDownloader
{
    Task<Stream> DownloadAsync(Uri uri, CancellationToken cancellationToken);
}
