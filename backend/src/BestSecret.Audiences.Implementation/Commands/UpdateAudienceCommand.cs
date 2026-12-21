using BestSecret.Sql.Commands;
using BestSecret.Audiences.Commands;
using BestSecret.Audiences.Exceptions;
using BestSecret.Audiences.Implementation.Validators;
using BestSecret.Audiences.Models;

namespace BestSecret.Audiences.Implementation.Commands;

internal sealed class UpdateAudienceCommand(IBestSecretCommand command, IAudienceValidator validator) : IUpdateAudienceCommand
{
    private const string Sql = """
        UPDATE audiences
        SET name_az = @nameAz,
            name_en = @nameEn,
            tagline_az = @taglineAz,
            tagline_en = @taglineEn,
            updated_at = now()
        WHERE id = @id
        """;

    public async Task ExecuteAsync(Guid id, UpdateAudienceModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var errors = validator.Validate(model);
        if (errors.Count > 0)
        {
            throw new AudienceValidationException(errors);
        }

        var parameters = new
        {
            id,
            nameAz = model.NameAz.Trim(),
            nameEn = model.NameEn.Trim(),
            taglineAz = OptionalText(model.TaglineAz),
            taglineEn = OptionalText(model.TaglineEn)
        };

        if (await command.ExecuteAsync(Sql, parameters) == 0)
        {
            throw new AudienceNotFoundException(id);
        }
    }

    private string? OptionalText(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
