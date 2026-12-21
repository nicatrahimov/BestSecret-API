using BestSecret.Categories.Models;

namespace BestSecret.Api.Features.Admin.Categories.Requests;

public sealed record CreateCategoryRequest
{
    public Guid? ParentId { get; init; }

    public string? NameAz { get; init; }

    public string? NameEn { get; init; }

    public bool IsActive { get; init; }

    // A new category is always appended after its siblings.
    public CreateCategoryModel ToModel() => new(ParentId, NameAz ?? string.Empty, NameEn ?? string.Empty, null, IsActive);
}
