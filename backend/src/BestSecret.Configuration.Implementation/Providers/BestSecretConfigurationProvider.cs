using BestSecret.Configuration.Implementation.Models;
using BestSecret.Configuration.Implementation.Services;

namespace BestSecret.Configuration.Implementation.Providers;

internal sealed class BestSecretConfigurationProvider(GlobalConfigurationService globalConfigurationService)
    : IBestSecretConfigurationProvider
{
    public IBestSecretConfiguration GetConfiguration()
    {
        var global = globalConfigurationService.GetGlobalConfiguration();

        return new BestSecretConfiguration(global);
    }
}
