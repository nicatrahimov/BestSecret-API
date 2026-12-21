using BestSecret.Settings.Models;

namespace BestSecret.Settings.Implementation.Validators;

internal interface IBannerValidator
{
    SaveBannerModel Validate(SaveBannerModel model);
}
