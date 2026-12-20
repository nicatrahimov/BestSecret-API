namespace BestSecret.Categories.Implementation.Queries.Rows;

internal sealed record AdminCategoryRow(
    Guid Id,
    Guid? ParentId,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
    string? ImageKey,
    bool IsActive,
    int SortOrder,
    int ProductCount);
