using BestSecret.Configuration.Global;
using Microsoft.Extensions.Configuration;

namespace BestSecret.Configuration.Implementation.Services;

internal sealed class GlobalConfigurationService(IConfiguration configuration)
{
    public GlobalConfiguration GetGlobalConfiguration()
    {
        return configuration.Get<GlobalConfiguration>()
            ?? throw new InvalidOperationException("Failed to bind GlobalConfiguration from appsettings.");
    }
}
