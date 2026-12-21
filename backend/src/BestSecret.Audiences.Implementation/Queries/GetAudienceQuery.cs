using BestSecret.Audiences.Models;
using BestSecret.Audiences.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Audiences.Implementation.Queries;

internal sealed class GetAudienceQuery(IBestSecretSingleOrDefaultQuery<AudienceModel> query) : IGetAudienceQuery
{
    private const string Sql = GetAudiencesQuery.SelectSql + "\nWHERE a.id = @id";

    public Task<AudienceModel?> QueryAsync(Guid id) => query.QueryAsync(Sql, new { id });
}
