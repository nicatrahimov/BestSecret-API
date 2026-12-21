using BestSecret.Api.Infrastructure.Auth;
using Microsoft.AspNetCore.Http;

namespace BestSecret.Api.Tests.Auth;

public sealed class AdminCookieWriterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
    private readonly AdminCookieWriter _writer = new(new FakeTimeProvider(Now));
    private readonly DefaultHttpContext _context = new();

    private string SetCookie() => _context.Response.Headers.SetCookie.ToString().ToLowerInvariant();

    [Fact]
    public void Write_sets_a_secure_http_only_strict_cookie_on_api_path()
    {
        _writer.Write(_context.Response, "the-token");

        var cookie = SetCookie();
        Assert.StartsWith("bs_admin=the-token", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("path=/api", cookie);
        Assert.Contains("max-age=28800", cookie);
        Assert.Contains("expires=sun, 20 dec 2026 18:00:00 gmt", cookie);
    }

    [Fact]
    public void Clear_writes_an_expired_cookie_on_the_same_path()
    {
        _writer.Clear(_context.Response);

        var cookie = SetCookie();
        Assert.StartsWith("bs_admin=;", cookie);
        Assert.Contains("max-age=0", cookie);
        Assert.Contains("expires=thu, 01 jan 1970 00:00:00 gmt", cookie);
        Assert.Contains("path=/api", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
    }
}
