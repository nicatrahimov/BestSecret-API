using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using BestSecret.Products.Models;

namespace BestSecret.Api.Features.Admin.Products.Requests;

public sealed record SaveProductRequest : IValidatableObject
{
    private const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    private const string SlugMessage = "Slug may contain lowercase letters, digits and single hyphens.";

    [Required]
    [MaxLength(100)]
    public string? Brand { get; init; }

    [MaxLength(200)]
    public string? NameAz { get; init; }

    [MaxLength(200)]
    public string? NameEn { get; init; }

    [RegularExpression(SlugPattern, ErrorMessage = SlugMessage)]
    [MaxLength(80)]
    public string? SlugAz { get; init; }

    [RegularExpression(SlugPattern, ErrorMessage = SlugMessage)]
    [MaxLength(80)]
    public string? SlugEn { get; init; }

    [MaxLength(5000)]
    public string? DescriptionAz { get; init; }

    [MaxLength(5000)]
    public string? DescriptionEn { get; init; }

    public bool IsActive { get; init; }

    public bool IsFeatured { get; init; }

    public bool IsBestSeller { get; init; }

    public bool IsNew { get; init; }

    public int SortOrder { get; init; }

    [MaxLength(500)]
    public string? ExternalRef { get; init; }

    // Guid? so that a JSON null reaches Validate and is reported under the list's key.
    public List<Guid?>? CategoryIds { get; init; }

    public List<Guid?>? AudienceIds { get; init; }

    [Required]
    [MinLength(1)]
    [MaxLength(50)]
    public List<SaveVariantRequest>? Variants { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Variants is not null && Variants.Contains(null!))
        {
            yield return new ValidationResult("Variants must not be null.", ["variants"]);
        }

        if (CategoryIds is not null && CategoryIds.Contains(null))
        {
            yield return new ValidationResult("Category ids must not be null.", ["categoryIds"]);
        }

        if (AudienceIds is not null && AudienceIds.Contains(null))
        {
            yield return new ValidationResult("Audience ids must not be null.", ["audienceIds"]);
        }
    }

    public SaveProductModel ToModel() => new(
        Brand ?? string.Empty,
        NameAz ?? string.Empty,
        NameEn ?? string.Empty,
        SlugAz,
        SlugEn,
        DescriptionAz,
        DescriptionEn,
        IsActive,
        IsFeatured,
        IsBestSeller,
        IsNew,
        SortOrder,
        ExternalRef,
        [.. (CategoryIds ?? []).Select(i => i!.Value)],
        [.. (AudienceIds ?? []).Select(i => i!.Value)],
        [.. (Variants ?? []).Select(v => v.ToModel())]);
}
