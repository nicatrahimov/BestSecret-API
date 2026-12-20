using BestSecret.Configuration;
using BestSecret.Configuration.Global;

namespace BestSecret.Api.Tests.Auth;

internal sealed class FakeConfiguration : IBestSecretConfiguration
{
    public const string SigningKey = "unit-test-signing-key-0123456789-abcdefghijklmnop";

    public GlobalConfiguration Global { get; } = new(
        new DatabaseConfiguration(string.Empty),
        new SiteConfiguration(new Uri("https://bestsecret.test")),
        new ApiConfiguration(false),
        new JwtConfiguration(SigningKey),
        new AdminConfiguration(null, null, 1000),
        new StorageConfiguration(string.Empty));
}
