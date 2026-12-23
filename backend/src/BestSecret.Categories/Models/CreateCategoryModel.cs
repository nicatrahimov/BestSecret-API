namespace BestSecret.Categories.Models;

/// <summary>A null <paramref name="SortOrder"/> appends the category after the last sibling.</summary>
public sealed record CreateCategoryModel(Guid? ParentId, string NameAz, string NameEn, int? SortOrder, bool IsActive)
{
    public string? ImportSlug { get; init; }
}
