using BestSecret.Settings.Models;

namespace BestSecret.Settings.Commands;

public interface ISaveBannerCommand
{
    Task<Guid> ExecuteAsync(Guid? bannerId, SaveBannerModel model);
}
