using System.Security.Claims;
using System.Text;
using BestSecret.Admins.Models;
using BestSecret.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BestSecret.Api.Infrastructure.Auth;

internal sealed class AdminTokenIssuer(IBestSecretConfiguration configuration, TimeProvider timeProvider) : IAdminTokenIssuer
{
    private readonly JsonWebTokenHandler _handler = new();

    public string Issue(AdminUserModel admin)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration.Global.Jwt.SigningKey));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = AdminAuthConstants.Issuer,
            Audience = AdminAuthConstants.Audience,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, admin.Id.ToString()),
                new Claim("name", admin.Username),
                new Claim("pwd_version", admin.PasswordChangedAt.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture))
            ]),
            IssuedAt = now,
            NotBefore = now,
            Expires = now + AdminAuthConstants.Lifetime,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return _handler.CreateToken(descriptor);
    }
}
