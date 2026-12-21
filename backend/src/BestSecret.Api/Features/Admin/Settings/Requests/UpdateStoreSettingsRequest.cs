using BestSecret.Settings.Models;

namespace BestSecret.Api.Features.Admin.Settings.Requests;

public sealed record UpdateStoreSettingsRequest
{
    public string? WhatsappNumber { get; init; }

    public string? PhoneDisplay { get; init; }

    public string? Email { get; init; }

    public string? AddressAz { get; init; }

    public string? AddressEn { get; init; }

    public string? InstagramUrl { get; init; }

    public string? FacebookUrl { get; init; }

    public string? TiktokUrl { get; init; }

    public UpdateStoreSettingsModel ToModel() => new(
        WhatsappNumber ?? string.Empty,
        PhoneDisplay,
        Email,
        AddressAz,
        AddressEn,
        InstagramUrl,
        FacebookUrl,
        TiktokUrl);
}
