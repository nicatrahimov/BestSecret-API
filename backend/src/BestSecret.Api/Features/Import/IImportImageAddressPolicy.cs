using System.Net;

namespace BestSecret.Api.Features.Import;

internal interface IImportImageAddressPolicy
{
    Uri Parse(string? value);

    bool IsPublic(IPAddress address);

    ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken);
}
