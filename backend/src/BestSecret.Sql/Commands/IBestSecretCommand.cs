namespace BestSecret.Sql.Commands;

public interface IBestSecretCommand
{
    /// <summary>Executes the statement and returns the number of affected rows.</summary>
    Task<int> ExecuteAsync(string sql, object? parameters = null);
}
