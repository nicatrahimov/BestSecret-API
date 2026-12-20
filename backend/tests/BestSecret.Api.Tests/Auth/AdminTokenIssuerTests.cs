using System.Text;
using BestSecret.Admins.Models;
using BestSecret.Api.Infrastructure.Auth;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BestSecret.Api.Tests.Auth;

public sealed class AdminTokenIssuerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
    private readonly AdminUserModel _admin = new(Guid.CreateVersion7(), "alice", Now.UtcDateTime, null);
    private readonly AdminTokenIssuer _issuer = new(new FakeConfiguration(), new FakeTimeProvider(Now));

    private static TokenValidationParameters Parameters(string key) => new()
    {
        ValidIssuer = "bestsecret",
        ValidAudience = "bestsecret",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidateLifetime = false
    };

    [Fact]
    public async Task Token_validates_with_the_signing_key_and_carries_claims()
    {
        var token = _issuer.Issue(_admin);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(FakeConfiguration.SigningKey));

        Assert.True(result.IsValid);
        var jwt = (JsonWebToken)result.SecurityToken;
        Assert.Equal(_admin.Id.ToString(), jwt.Subject);
        Assert.Equal("alice", jwt.GetClaim("name").Value);
        Assert.Equal("bestsecret", jwt.Issuer);
        Assert.Contains("bestsecret", jwt.Audiences);
    }

    [Fact]
    public async Task Token_does_not_validate_with_another_key()
    {
        var token = _issuer.Issue(_admin);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token, Parameters("another-signing-key-0123456789-abcdefghijklmnopqrstu"));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Token_expires_eight_hours_after_it_was_issued()
    {
        var jwt = new JsonWebToken(_issuer.Issue(_admin));

        Assert.Equal(Now.UtcDateTime, jwt.IssuedAt);
        Assert.Equal(TimeSpan.FromHours(8), jwt.ValidTo - jwt.IssuedAt);
    }
}
