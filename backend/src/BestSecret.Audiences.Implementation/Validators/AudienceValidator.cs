using BestSecret.Audiences.Models;

namespace BestSecret.Audiences.Implementation.Validators;

internal sealed class AudienceValidator : IAudienceValidator
{
    public Dictionary<string, string[]> Validate(UpdateAudienceModel model)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateName(errors, "nameAz", model.NameAz);
        ValidateName(errors, "nameEn", model.NameEn);
        ValidateTagline(errors, "taglineAz", model.TaglineAz);
        ValidateTagline(errors, "taglineEn", model.TaglineEn);

        return errors;
    }

    private void ValidateName(Dictionary<string, string[]> errors, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[key] = ["Name is required."];
        }
        else if (value.Length > 100)
        {
            errors[key] = ["Name must be at most 100 characters."];
        }
    }

    private void ValidateTagline(Dictionary<string, string[]> errors, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length > 200)
        {
            errors[key] = ["Tagline must be at most 200 characters."];
        }
    }
}
