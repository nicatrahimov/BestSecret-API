using BestSecret.Logging;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Categories.Implementation.Commands;

internal sealed class SetCategoryImageCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore,
    IBestSecretLogger logger) : ISetCategoryImageCommand
{
    private const string CurrentSql = """
        SELECT c.image_key AS "ImageKey"
        FROM categories c
        WHERE c.id = @id FOR UPDATE
        """;

    private const string UpdateSql = "UPDATE categories SET image_key = @imageKey, updated_at = now() WHERE id = @id";

    public async Task<string> ExecuteAsync(Guid categoryId, Stream file)
    {
        ArgumentNullException.ThrowIfNull(file);

        var transaction = await transactionFactory.BeginAsync();
        string? oldKey;
        string imageKey;
        try
        {
            var row = await transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(CurrentSql, new { id = categoryId })
                ?? throw new CategoryNotFoundException(categoryId);
            oldKey = row.ImageKey;
            imageKey = (await imageStore.SaveAsync(file, $"categories/{categoryId}")).Key;
            try
            {
                if (await transaction.ExecuteAsync(UpdateSql, new { id = categoryId, imageKey }) == 0)
                {
                    throw new CategoryNotFoundException(categoryId);
                }
            }
            catch
            {
                await TryDeleteAsync(imageKey);
                throw;
            }

            try
            {
                await transaction.CommitAsync();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Category {Id} image commit unknown. Check {OldKey} and {Key}.", categoryId, oldKey, imageKey);
                throw;
            }
        }
        finally
        {
            try
            {
                await transaction.DisposeAsync();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not dispose transaction for {OwnerId}.", categoryId);
            }
        }

        if (oldKey is not null && oldKey != imageKey)
        {
            await TryDeleteAsync(oldKey);
        }

        return imageKey;
    }

    private async Task TryDeleteAsync(string key)
    {
        try
        {
            await imageStore.DeleteAsync(key);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Retry image cleanup for {Key}.", key);
        }
    }
}
