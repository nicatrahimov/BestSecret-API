using System.Collections.Immutable;
using BestSecret.Admins.Implementation.Queries;
using BestSecret.Admins.Models;
using BestSecret.Sql.Queries;
using NSubstitute;

namespace BestSecret.Admins.Tests.Queries;

public sealed class GetAdminUsersQueryTests
{
    private readonly IBestSecretQuery<AdminUserModel> _query = Substitute.For<IBestSecretQuery<AdminUserModel>>();
    private readonly GetAdminUsersQuery _sut;

    public GetAdminUsersQueryTests()
    {
        _sut = new GetAdminUsersQuery(_query);
    }

    [Fact]
    public async Task Returns_the_admins_ordered_by_lower_cased_username()
    {
        var admins = ImmutableList.Create(new AdminUserModel(Guid.CreateVersion7(), "admin", DateTime.UtcNow, null));
        _query.QueryAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(admins);

        var result = await _sut.QueryAsync();

        Assert.Same(admins, result);
        await _query.Received(1).QueryAsync(Arg.Is<string>(s => s.Contains("ORDER BY lower(a.username)")), Arg.Any<object?>());
    }

    [Fact]
    public async Task Never_selects_the_password_hash()
    {
        _query.QueryAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList<AdminUserModel>.Empty);

        await _sut.QueryAsync();

        await _query.Received(1).QueryAsync(Arg.Is<string>(s => !s.Contains("password")), Arg.Any<object?>());
    }
}
