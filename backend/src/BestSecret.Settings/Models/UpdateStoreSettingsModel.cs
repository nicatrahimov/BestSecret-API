namespace BestSecret.Settings.Models;

public sealed record UpdateStoreSettingsModel(
    string WhatsappNumber,
    string? PhoneDisplay,
    string? Email,
    string? AddressAz,
    string? AddressEn,
    string? InstagramUrl,
    string? FacebookUrl,
    string? TiktokUrl);
