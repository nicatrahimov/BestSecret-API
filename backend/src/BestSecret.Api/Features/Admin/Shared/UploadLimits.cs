namespace BestSecret.Api.Features.Admin.Shared;

/// <summary>Limits shared by the single- and multi-file image upload requests.</summary>
public sealed class UploadLimits
{
    public const long MaxFileBytes = 10_485_760;
}
