namespace BestSecret.Api.Features.Admin.Shared;

/// <summary>Limits shared by the single- and multi-file image upload requests and endpoints.</summary>
public sealed class UploadLimits
{
    public const long MaxFileBytes = 10_485_760;

    // Request caps leave headroom above the file limit so an oversized file reaches validation (400) instead of a framework error.
    public const long SingleFileRequestBytes = 20_000_000;

    public const long MultiFileRequestBytes = 110_000_000;
}
