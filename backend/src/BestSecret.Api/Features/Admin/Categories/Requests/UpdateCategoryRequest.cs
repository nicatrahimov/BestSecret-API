using BestSecret.Categories.Models;

namespace BestSecret.Api.Features.Admin.Categories.Requests;

public sealed record UpdateCategoryRequest
{
    public Guid? ParentId { get; init; }

    public string? NameAz { get; init; }

    public string? NameEn { get; init; }

    public string? SlugAz { get; init; }

    public string? SlugEn { get; init; }

    public bool IsActive { get; init; }

    public UpdateCategoryModel ToModel() => new(
        ParentId, NameAz ?? string.Empty, NameEn ?? string.Empty, SlugAz ?? string.Empty, SlugEn ?? string.Empty, IsActive);
}
