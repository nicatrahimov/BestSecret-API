namespace BestSecret.Sql.Queries;

public interface IBestSecretSingleOrDefaultQuery<T>
{
    Task<T?> QueryAsync(string sql, object? parameters = null);
}
