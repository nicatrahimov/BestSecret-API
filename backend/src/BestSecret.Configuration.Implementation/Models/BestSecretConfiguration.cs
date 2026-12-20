using BestSecret.Configuration.Global;

namespace BestSecret.Configuration.Implementation.Models;

internal sealed record BestSecretConfiguration(GlobalConfiguration Global) : IBestSecretConfiguration;
