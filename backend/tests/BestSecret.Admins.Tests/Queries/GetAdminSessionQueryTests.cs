using BestSecret.Admins.Implementation.Queries;
using BestSecret.Admins.Models;
using BestSecret.Sql.Queries;
using NSubstitute;

namespace BestSecret.Admins.Tests.Queries;

public sealed class GetAdminSessionQueryTests
{
    private readonly IBestSecretSingleOrDefaultQuery<AdminSessionModel> _query = Substitute.For<IBestSecretSingleOrDefaultQuery<AdminSessionModel>>();
    private readonly GetAdminSessionQuery _sut;

    public GetAdminSessionQueryTests()
    {
        _sut = new GetAdminSessionQuery(_query);
    }

    [Fact]
    public async Task Returns_the_session_found_for_the_admin_id()
    {
        var id = Guid.CreateVersion7();
        var session = new AdminSessionModel(id, "admin", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _query.QueryAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(session);

        var result = await _sut.QueryAsync(id);

        Assert.Same(session, result);
        await _query.Received(1).QueryAsync(Arg.Is<string>(s => s.Contains("password_changed_at")), Arg.Is<object?>(p => p!.ToString()!.Contains(id.ToString())));
    }

    [Fact]
    public async Task Returns_null_for_an_unknown_admin()
    {
        var result = await _sut.QueryAsync(Guid.CreateVersion7());

        Assert.Null(result);
    }
}
