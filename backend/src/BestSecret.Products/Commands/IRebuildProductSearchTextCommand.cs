namespace BestSecret.Products.Commands;

public interface IRebuildProductSearchTextCommand
{
    /// <summary>
    /// Recomputes the search text of every product linked to the category or to one of its children,
    /// in one transaction, and returns how many products were rebuilt.
    /// </summary>
    Task<int> ExecuteAsync(Guid categoryId);
}
