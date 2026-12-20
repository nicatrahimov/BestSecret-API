namespace BestSecret.Categories.Models;

public sealed record AdminCategoryModel(
    Guid Id,
    Guid? ParentId,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
    string? ImageKey,
    bool IsActive,
    int SortOrder);
