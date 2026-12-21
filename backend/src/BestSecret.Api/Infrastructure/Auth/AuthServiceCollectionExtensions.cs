using System.Text;
using System.Threading.RateLimiting;
using BestSecret.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace BestSecret.Api.Infrastructure.Auth;

internal static class AuthServiceCollectionExtensions
{
    public static IServiceCollection AddBestSecretAuth(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IAdminTokenIssuer, AdminTokenIssuer>();
        services.AddSingleton<IAdminCookieWriter, AdminCookieWriter>();
        services.AddScoped<ICurrentAdmin, CurrentAdmin>();
        services.AddScoped<AdminSessionValidator>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IBestSecretConfiguration>((options, configuration) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = AdminAuthConstants.Issuer,
                    ValidateAudience = true,
                    ValidAudience = AdminAuthConstants.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration.Global.Jwt.SigningKey)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "name"
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        context.Token = context.Request.Cookies[AdminAuthConstants.CookieName];
                        if (string.IsNullOrWhiteSpace(context.Token))
                        {
                            context.NoResult();
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var subject = context.Principal?.FindFirst("sub")?.Value;
                        if (!Guid.TryParse(subject, out var adminId) || !long.TryParse(context.Principal?.FindFirst("pwd_version")?.Value, out var version))
                        {
                            context.Fail("Invalid token.");
                            return;
                        }

                        var validator = context.HttpContext.RequestServices.GetRequiredService<AdminSessionValidator>();
                        if (!await validator.IsValidAsync(adminId, version))
                        {
                            context.Fail("The admin session is no longer valid.");
                        }
                    }
                };
            });

        services.AddAuthorization();

        services
            .AddOptions<RateLimiterOptions>()
            .Configure<IBestSecretConfiguration>((options, configuration) =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(AdminAuthConstants.LoginRateLimitPolicy, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = configuration.Global.Admin.LoginAttemptsPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        }));
            });
        services.AddRateLimiter(_ => { });

        return services;
    }
}
