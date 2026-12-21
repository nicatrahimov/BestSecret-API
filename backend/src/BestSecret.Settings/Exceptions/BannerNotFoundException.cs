using BestSecret.Common.Exceptions;

namespace BestSecret.Settings.Exceptions;

public sealed class BannerNotFoundException(Guid bannerId)
    : NotFoundException($"Banner {bannerId} was not found.")
{
    public Guid BannerId { get; } = bannerId;
}
