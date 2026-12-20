using System.Collections.Immutable;

namespace BestSecret.Categories.Models;

public sealed record CategoryNodeModel(
    Guid Id,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
    string? ImageKey,
    int ProductCount,
    ImmutableList<CategoryNodeModel> Children);
