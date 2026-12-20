namespace BestSecret.Api.Infrastructure.Auth;

internal static class AdminAuthConstants
{
    public const string CookieName = "bs_admin";
    public const string CookiePath = "/api";
    public const string Issuer = "bestsecret";
    public const string Audience = "bestsecret";
    public const string LoginRateLimitPolicy = "login";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);
}
