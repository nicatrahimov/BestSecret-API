using BestSecret.Api.Features.Admin.Shared;

namespace BestSecret.Api.Features.Import;

internal sealed class ImportImageDownloader(HttpClient http, IImportImageAddressPolicy policy) : IImportImageDownloader
{
    private const int MaxRedirects = 3;
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromSeconds(20);

    public async Task<Stream> DownloadAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(DownloadTimeout);
        for (var redirects = 0; ; redirects++)
        {
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308 && response.Headers.Location is { } location)
            {
                if (redirects == MaxRedirects)
                {
                    throw new InvalidDataException("Image download exceeded the redirect limit.");
                }

                uri = policy.Parse(new Uri(uri, location).AbsoluteUri);
                continue;
            }

            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > UploadLimits.MaxFileBytes)
            {
                throw new InvalidDataException("Image exceeds the 10 MB limit.");
            }

            return await ReadImageAsync(response.Content, timeout.Token);
        }
    }

    private async Task<Stream> ReadImageAsync(HttpContent content, CancellationToken cancellationToken)
    {
        await using var source = await content.ReadAsStreamAsync(cancellationToken);
        var result = new MemoryStream();
        try
        {
            var buffer = new byte[64 * 1024];
            int read;
            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                if (result.Length + read > UploadLimits.MaxFileBytes)
                {
                    throw new InvalidDataException("Image exceeds the 10 MB limit.");
                }
                await result.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
            if (result.Length == 0)
            {
                throw new InvalidDataException("Image response was empty.");
            }
            result.Position = 0;
            return result;
        }
        catch
        {
            await result.DisposeAsync();
            throw;
        }
    }
}
