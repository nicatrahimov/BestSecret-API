using System.Net;
using BestSecret.Api.Features.Admin.Shared;
using BestSecret.Api.Features.Import;

namespace BestSecret.Api.Tests.Import;

public sealed class ImportImageDownloaderTests
{
    [Fact]
    public async Task Follows_permitted_redirect_and_returns_rewound_bytes()
    {
        using var http = new HttpClient(new ImportHttpHandler(request =>
            request.RequestUri!.AbsolutePath == "/original"
                ? new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri("/new", UriKind.Relative) } }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) }));
        var downloader = new ImportImageDownloader(http, new ImportImageAddressPolicy());

        await using var image = await downloader.DownloadAsync(new Uri("https://images.example.com/original"), CancellationToken.None);

        Assert.Equal(0, image.Position);
        Assert.Equal(3, image.Length);
    }

    [Fact]
    public async Task Rejects_invalid_redirect_target_and_oversized_images()
    {
        using var http = new HttpClient(new ImportHttpHandler(request =>
            request.RequestUri!.AbsolutePath == "/redirect"
                ? new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri("http://localhost/image") } }
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent([1]) { Headers = { ContentLength = UploadLimits.MaxFileBytes + 1 } }
                }));
        var downloader = new ImportImageDownloader(http, new ImportImageAddressPolicy());

        await Assert.ThrowsAsync<InvalidDataException>(() => downloader.DownloadAsync(new Uri("https://images.example.com/redirect"), CancellationToken.None));
        await Assert.ThrowsAsync<InvalidDataException>(() => downloader.DownloadAsync(new Uri("https://images.example.com/large"), CancellationToken.None));
    }
}
