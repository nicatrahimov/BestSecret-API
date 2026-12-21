using BestSecret.Sql.Commands;
using BestSecret.Settings.Commands;
using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Validators;
using BestSecret.Settings.Models;

namespace BestSecret.Settings.Implementation.Commands;

internal sealed class UpdateStoreSettingsCommand(IBestSecretCommand command, IStoreSettingsValidator validator) : IUpdateStoreSettingsCommand
{
    private const string Sql = """
        UPDATE store_settings
        SET whatsapp_number = @whatsappNumber,
            phone_display = @phoneDisplay,
            email = @email,
            address_az = @addressAz,
            address_en = @addressEn,
            instagram_url = @instagramUrl,
            facebook_url = @facebookUrl,
            tiktok_url = @tiktokUrl,
            updated_at = now()
        WHERE id = 1
        """;

    public async Task ExecuteAsync(UpdateStoreSettingsModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var errors = validator.Validate(model);
        if (errors.Count > 0)
        {
            throw new StoreSettingsValidationException(errors);
        }

        var parameters = new
        {
            whatsappNumber = model.WhatsappNumber,
            phoneDisplay = OptionalText(model.PhoneDisplay),
            email = OptionalText(model.Email),
            addressAz = OptionalText(model.AddressAz),
            addressEn = OptionalText(model.AddressEn),
            instagramUrl = OptionalText(model.InstagramUrl),
            facebookUrl = OptionalText(model.FacebookUrl),
            tiktokUrl = OptionalText(model.TiktokUrl)
        };

        await command.ExecuteAsync(Sql, parameters);
    }

    private string? OptionalText(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
