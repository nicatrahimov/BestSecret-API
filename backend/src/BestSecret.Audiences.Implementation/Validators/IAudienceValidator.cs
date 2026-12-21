using BestSecret.Audiences.Models;

namespace BestSecret.Audiences.Implementation.Validators;

internal interface IAudienceValidator
{
    Dictionary<string, string[]> Validate(UpdateAudienceModel model);
}
