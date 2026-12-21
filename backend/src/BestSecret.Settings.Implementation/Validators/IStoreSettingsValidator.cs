using BestSecret.Settings.Models;

namespace BestSecret.Settings.Implementation.Validators;

internal interface IStoreSettingsValidator
{
    Dictionary<string, string[]> Validate(UpdateStoreSettingsModel model);
}
