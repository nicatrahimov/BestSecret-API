using System.Text;
using BestSecret.Configuration.Global;
using Microsoft.Extensions.Configuration;

namespace BestSecret.Configuration.Implementation.Services;

internal sealed class GlobalConfigurationService(IConfiguration configuration, bool requireJwtSigningKey)
{
    private const int MinSigningKeyBytes = 32;

    public GlobalConfiguration GetGlobalConfiguration()
    {
        var global = configuration.Get<GlobalConfiguration>()
            ?? throw new InvalidOperationException("Failed to bind GlobalConfiguration from appsettings.");

        if (requireJwtSigningKey && Encoding.UTF8.GetByteCount(global.Jwt.SigningKey) < MinSigningKeyBytes)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes.");
        }

        return global;
    }
}
