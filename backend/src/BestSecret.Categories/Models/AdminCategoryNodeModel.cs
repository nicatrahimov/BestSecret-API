using System.Collections.Immutable;

namespace BestSecret.Categories.Models;

public sealed record AdminCategoryNodeModel(
    Guid Id,
    Guid? ParentId,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
    string? ImageKey,
    bool IsActive,
    int SortOrder,
    int ProductCount,
    ImmutableList<AdminCategoryNodeModel> Children);
