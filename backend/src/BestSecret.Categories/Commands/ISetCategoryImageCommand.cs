namespace BestSecret.Categories.Commands;

public interface ISetCategoryImageCommand
{
    /// <summary>
    /// Stores the image under <c>categories/{id}</c>, points the category at it and returns the new key; the previous
    /// image is deleted after the commit. Throws <see cref="Exceptions.CategoryNotFoundException"/> for an unknown id
    /// before any write; a failed update deletes the new image.
    /// </summary>
    Task<string> ExecuteAsync(Guid categoryId, Stream file);
}
