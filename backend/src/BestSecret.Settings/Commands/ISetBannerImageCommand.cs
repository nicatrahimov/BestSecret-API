namespace BestSecret.Settings.Commands;

public interface ISetBannerImageCommand
{
    Task<string> ExecuteAsync(Guid bannerId, Stream file);
}
