using BestSecret.Settings.Models;

namespace BestSecret.Settings.Commands;

public interface IUpdateStoreSettingsCommand
{
    Task ExecuteAsync(UpdateStoreSettingsModel model);
}
