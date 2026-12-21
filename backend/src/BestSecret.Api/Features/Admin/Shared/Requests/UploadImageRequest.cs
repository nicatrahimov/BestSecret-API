using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Shared.Requests;

/// <summary>One image in the form field <c>file</c>; used by the category, audience and banner image endpoints.</summary>
public sealed record UploadImageRequest : IValidatableObject
{
    // Nullable so that a request without a file reaches Validate instead of an implicit [Required] error.
    [FromForm(Name = "file")]
    public IFormFile? File { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var accessor = validationContext.GetService(typeof(IHttpContextAccessor)) as IHttpContextAccessor;
        var request = accessor?.HttpContext?.Request;
        if (File is null || (request is { HasFormContentType: true } && request.Form.Files.Count != 1))
        {
            yield return new ValidationResult("Upload exactly 1 file.", ["file"]);

            yield break;
        }

        if (File.Length is < 1 or > UploadLimits.MaxFileBytes)
        {
            yield return new ValidationResult("The file must be at most 10 MB.", ["file"]);
        }
    }

    /// <summary>Opens a stream over the file; the caller disposes it.</summary>
    public Stream OpenStream() => File!.OpenReadStream();
}
