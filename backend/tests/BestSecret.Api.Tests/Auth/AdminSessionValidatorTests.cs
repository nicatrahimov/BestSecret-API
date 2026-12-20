using BestSecret.Admins.Models;
using BestSecret.Admins.Queries;
using BestSecret.Api.Infrastructure.Auth;
using NSubstitute;

namespace BestSecret.Api.Tests.Auth;

public sealed class AdminSessionValidatorTests
{
    private static readonly DateTime PasswordChangedAt = new(2026, 12, 20, 10, 0, 0, 900, DateTimeKind.Utc);
    private readonly IGetAdminSessionQuery _query = Substitute.For<IGetAdminSessionQuery>();
    private readonly Guid _adminId = Guid.CreateVersion7();
    private readonly AdminSessionValidator _validator;

    public AdminSessionValidatorTests() => _validator = new AdminSessionValidator(_query);

    private void AdminExists() =>
        _query.QueryAsync(_adminId).Returns(new AdminSessionModel(_adminId, "alice", PasswordChangedAt));

    [Fact]
    public async Task Missing_admin_is_invalid()
    {
        _query.QueryAsync(_adminId).Returns((AdminSessionModel?)null);

        Assert.False(await _validator.IsValidAsync(_adminId, new DateTimeOffset(PasswordChangedAt)));
    }

    [Fact]
    public async Task Token_issued_one_second_before_the_password_change_is_invalid()
    {
        AdminExists();
        var issuedAt = new DateTimeOffset(new DateTime(2026, 12, 20, 9, 59, 59, DateTimeKind.Utc));

        Assert.False(await _validator.IsValidAsync(_adminId, issuedAt));
    }

    [Fact]
    public async Task Token_issued_in_the_same_second_is_valid()
    {
        AdminExists();
        var issuedAt = new DateTimeOffset(new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc));

        Assert.True(await _validator.IsValidAsync(_adminId, issuedAt));
    }

    [Fact]
    public async Task Token_issued_later_is_valid()
    {
        AdminExists();
        var issuedAt = new DateTimeOffset(new DateTime(2026, 12, 20, 10, 5, 0, DateTimeKind.Utc));

        Assert.True(await _validator.IsValidAsync(_adminId, issuedAt));
    }
}
