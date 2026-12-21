using BestSecret.Audiences.Models;

namespace BestSecret.Audiences.Queries;

public interface IGetAudienceQuery
{
    Task<AudienceModel?> QueryAsync(Guid id);
}
