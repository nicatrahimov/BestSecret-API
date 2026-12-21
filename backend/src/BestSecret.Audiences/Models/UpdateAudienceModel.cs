namespace BestSecret.Audiences.Models;

public sealed record UpdateAudienceModel(
    string NameAz,
    string NameEn,
    string? TaglineAz,
    string? TaglineEn);
