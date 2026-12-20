using System.Collections.Immutable;

namespace BestSecret.Sql.Queries;

public interface IBestSecretQuery<T>
{
    Task<ImmutableList<T>> QueryAsync(string sql, object? parameters = null);
}
