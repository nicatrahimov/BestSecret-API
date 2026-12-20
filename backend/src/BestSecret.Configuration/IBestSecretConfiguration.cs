using BestSecret.Configuration.Global;

namespace BestSecret.Configuration;

public interface IBestSecretConfiguration
{
    GlobalConfiguration Global { get; }
}
