using BestSecret.Admins.Queries;

namespace BestSecret.Api.Infrastructure.Auth;

/// <summary>Rejects tokens of deleted admins and tokens for superseded credentials.</summary>
internal sealed class AdminSessionValidator(IGetAdminSessionQuery getAdminSessionQuery)
{
    public async Task<bool> IsValidAsync(Guid adminId, long version)
    {
        var session = await getAdminSessionQuery.QueryAsync(adminId);
        return session?.PasswordChangedAt.Ticks == version;
    }
}
