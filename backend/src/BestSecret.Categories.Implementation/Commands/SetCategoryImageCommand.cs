using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Categories.Implementation.Commands;

internal sealed class SetCategoryImageCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore) : ISetCategoryImageCommand
{
    private const string CurrentSql = """
        SELECT c.image_key AS "ImageKey"
        FROM categories c
        WHERE c.id = @id
        """;

    private const string UpdateSql = "UPDATE categories SET image_key = @imageKey, updated_at = now() WHERE id = @id";

    public async Task<string> ExecuteAsync(Guid categoryId, Stream file)
    {
        ArgumentNullException.ThrowIfNull(file);

        var oldKey = await GetCurrentKeyAsync(categoryId);

        var saved = await imageStore.SaveAsync(file, $"categories/{categoryId}");
        try
        {
            await UpdateAsync(categoryId, saved.Key);
        }
        catch
        {
            await imageStore.DeleteAsync(saved.Key);

            throw;
        }

        // After the commit: a failed delete leaves orphan files, never a category pointing at missing files.
        if (oldKey is not null)
        {
            await imageStore.DeleteAsync(oldKey);
        }

        return saved.Key;
    }

    private async Task<string?> GetCurrentKeyAsync(Guid categoryId)
    {
        await using var transaction = await transactionFactory.BeginAsync();
        var row = await transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(CurrentSql, new { id = categoryId })
            ?? throw new CategoryNotFoundException(categoryId);

        return row.ImageKey;
    }

    private async Task UpdateAsync(Guid categoryId, string imageKey)
    {
        await using var transaction = await transactionFactory.BeginAsync();
        if (await transaction.ExecuteAsync(UpdateSql, new { id = categoryId, imageKey }) == 0)
        {
            throw new CategoryNotFoundException(categoryId);
        }

        await transaction.CommitAsync();
    }
}
