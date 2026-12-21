using BestSecret.Settings.Models;
using BestSecret.Settings.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Settings.Implementation.Queries;

internal sealed class GetAdminBannerQuery(IBestSecretSingleOrDefaultQuery<AdminBannerModel> query) : IGetAdminBannerQuery
{
    private const string Sql = GetAdminBannersQuery.SelectSql + "\nWHERE b.id = @id";

    public Task<AdminBannerModel?> QueryAsync(Guid id) => query.QueryAsync(Sql, new { id });
}
