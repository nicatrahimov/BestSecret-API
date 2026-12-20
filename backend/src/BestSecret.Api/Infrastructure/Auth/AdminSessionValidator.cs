using BestSecret.Admins.Queries;

namespace BestSecret.Api.Infrastructure.Auth;

/// <summary>Rejects tokens of deleted admins and tokens issued before the admin's last password change.</summary>
internal sealed class AdminSessionValidator(IGetAdminSessionQuery getAdminSessionQuery)
{
    public async Task<bool> IsValidAsync(Guid adminId, DateTimeOffset issuedAt)
    {
        var session = await getAdminSessionQuery.QueryAsync(adminId);
        if (session is null)
        {
            return false;
        }

        var passwordChangedAt = new DateTimeOffset(DateTime.SpecifyKind(session.PasswordChangedAt, DateTimeKind.Utc));

        return issuedAt.ToUnixTimeSeconds() >= passwordChangedAt.ToUnixTimeSeconds();
    }
}
