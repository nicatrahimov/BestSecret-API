using BestSecret.Audiences.Models;

namespace BestSecret.Api.Features.Admin.Audiences.Requests;

public sealed record UpdateAudienceRequest
{
    public string? NameAz { get; init; }

    public string? NameEn { get; init; }

    public string? TaglineAz { get; init; }

    public string? TaglineEn { get; init; }

    public UpdateAudienceModel ToModel() => new(
        NameAz ?? string.Empty,
        NameEn ?? string.Empty,
        TaglineAz,
        TaglineEn);
}
