using System.Net.Mail;
using BestSecret.Settings.Models;

namespace BestSecret.Settings.Implementation.Validators;

internal sealed class StoreSettingsValidator : IStoreSettingsValidator
{
    public Dictionary<string, string[]> Validate(UpdateStoreSettingsModel model)
    {
        var errors = new Dictionary<string, string[]>();
        if (model.WhatsappNumber is not { Length: >= 8 and <= 15 } number || !number.All(char.IsAsciiDigit))
        {
            errors["whatsappNumber"] = ["Enter the number with country code, digits only, e.g. 994703408434."];
        }

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var email = model.Email.Trim();
            if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            {
                errors["email"] = ["Enter a valid email address."];
            }
        }

        ValidateUrl(errors, "instagramUrl", model.InstagramUrl);
        ValidateUrl(errors, "facebookUrl", model.FacebookUrl);
        ValidateUrl(errors, "tiktokUrl", model.TiktokUrl);
        ValidateLength(errors, "phoneDisplay", model.PhoneDisplay, 30);
        ValidateLength(errors, "addressAz", model.AddressAz, 300);
        ValidateLength(errors, "addressEn", model.AddressEn, 300);

        return errors;
    }

    private void ValidateUrl(Dictionary<string, string[]> errors, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var url = value.Trim();
        if ((!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Host.Length == 0
            || !uri.IsWellFormedOriginalString())
        {
            errors[key] = ["Enter an absolute HTTP or HTTPS URL."];
        }
    }

    private void ValidateLength(Dictionary<string, string[]> errors, string key, string? value, int max)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length > max)
        {
            errors[key] = [$"Must be at most {max} characters."];
        }
    }
}
