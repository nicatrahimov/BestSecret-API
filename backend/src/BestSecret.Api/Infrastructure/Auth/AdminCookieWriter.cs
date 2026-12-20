namespace BestSecret.Api.Infrastructure.Auth;

internal sealed class AdminCookieWriter(TimeProvider timeProvider) : IAdminCookieWriter
{
    public void Write(HttpResponse response, string token)
    {
        var options = CreateOptions();
        var expires = timeProvider.GetUtcNow() + AdminAuthConstants.Lifetime;
        options.Expires = expires;
        options.MaxAge = AdminAuthConstants.Lifetime;
        response.Cookies.Append(AdminAuthConstants.CookieName, token, options);
    }

    public void Clear(HttpResponse response)
    {
        var options = CreateOptions();
        options.Expires = DateTimeOffset.UnixEpoch;
        options.MaxAge = TimeSpan.Zero;
        response.Cookies.Append(AdminAuthConstants.CookieName, string.Empty, options);
    }

    private static CookieOptions CreateOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = AdminAuthConstants.CookiePath,
        IsEssential = true
    };
}
