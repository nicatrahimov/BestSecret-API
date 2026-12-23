using System.Collections.Immutable;

namespace BestSecret.Api.DevSeed.Entries;

internal sealed record ProductEntry(
    string ExternalRef, string Brand, string NameAz, string NameEn, string? DescriptionAz, string? DescriptionEn,
    bool? IsActive, bool IsFeatured, bool IsBestSeller, bool IsNew,
    ImmutableList<string> CategoryKeys, ImmutableList<string> AudienceCodes, ImmutableList<string> ImageUrls,
    ImmutableList<VariantEntry> Variants);
