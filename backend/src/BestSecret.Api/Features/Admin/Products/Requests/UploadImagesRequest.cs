using System.ComponentModel.DataAnnotations;
using System.Collections.Immutable;
using BestSecret.Api.Features.Admin.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Products.Requests;

public sealed record UploadImagesRequest : IValidatableObject
{
    public const int MaxFiles = 10;

    // Nullable so that a request without files reaches Validate instead of an implicit [Required] error.
    [FromForm(Name = "files")]
    public List<IFormFile>? Files { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Files is null || Files.Count is < 1 or > MaxFiles)
        {
            yield return new ValidationResult("Upload 1–10 files.", ["files"]);

            yield break;
        }

        if (Files.Any(f => f.Length is < 1 or > UploadLimits.MaxFileBytes))
        {
            yield return new ValidationResult("Each file must be at most 10 MB.", ["files"]);
        }
    }

    /// <summary>Opens a stream per file; the caller disposes them.</summary>
    public ImmutableList<Stream> OpenStreams() => [.. (Files ?? []).Select(f => f.OpenReadStream())];
}
