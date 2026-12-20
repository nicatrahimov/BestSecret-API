namespace BestSecret.Categories.Implementation.Queries.Rows;

internal sealed record CategoryRow(
    Guid Id,
    Guid? ParentId,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
    string? ImageKey,
    int ProductCount);
