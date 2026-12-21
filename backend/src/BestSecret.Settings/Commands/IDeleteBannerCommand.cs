namespace BestSecret.Settings.Commands;

public interface IDeleteBannerCommand
{
    Task ExecuteAsync(Guid bannerId);
}
