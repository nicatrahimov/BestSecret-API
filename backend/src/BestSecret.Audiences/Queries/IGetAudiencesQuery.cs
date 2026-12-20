using System.Collections.Immutable;
using BestSecret.Audiences.Models;

namespace BestSecret.Audiences.Queries;

public interface IGetAudiencesQuery
{
    Task<ImmutableList<AudienceModel>> QueryAsync();
}
