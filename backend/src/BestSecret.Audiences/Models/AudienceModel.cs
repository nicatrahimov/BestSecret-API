namespace BestSecret.Audiences.Models;

public sealed record AudienceModel(
    Guid Id,
    string Code,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
    string? TaglineAz,
    string? TaglineEn,
    string? ImageKey,
    int ProductCount);
