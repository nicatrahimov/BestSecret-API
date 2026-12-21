using System.Security.Claims;
using BestSecret.Api.Infrastructure.Auth;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace BestSecret.Api.Tests.Auth;

public sealed class CurrentAdminTests
{
    private readonly IHttpContextAccessor _accessor = Substitute.For<IHttpContextAccessor>();

    [Fact]
    public void Claims_map_to_id_and_username()
    {
        var id = Guid.CreateVersion7();
        var identity = new ClaimsIdentity([new Claim("sub", id.ToString()), new Claim("name", "alice")], "test");
        _accessor.HttpContext.Returns(new DefaultHttpContext { User = new ClaimsPrincipal(identity) });
        var current = new CurrentAdmin(_accessor);

        Assert.Equal(id, current.Id);
        Assert.Equal("alice", current.Username);
    }

    [Fact]
    public void No_principal_throws()
    {
        _accessor.HttpContext.Returns(new DefaultHttpContext());
        var current = new CurrentAdmin(_accessor);

        Assert.Throws<InvalidOperationException>(() => current.Id);
        Assert.Throws<InvalidOperationException>(() => current.Username);
    }

    [Fact]
    public void No_http_context_throws()
    {
        _accessor.HttpContext.Returns((HttpContext?)null);

        Assert.Throws<InvalidOperationException>(() => new CurrentAdmin(_accessor).Id);
    }
}
