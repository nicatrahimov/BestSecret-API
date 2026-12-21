using BestSecret.Audiences.Commands;
using BestSecret.Audiences.Exceptions;
using BestSecret.Audiences.Implementation.Commands.Rows;
using BestSecret.Logging;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Audiences.Implementation.Commands;

internal sealed class SetAudienceImageCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore,
    IBestSecretLogger logger) : ISetAudienceImageCommand
{
    private const string CurrentSql = """
        SELECT a.image_key AS "ImageKey"
        FROM audiences a
        WHERE a.id = @id
        FOR UPDATE
        """;

    private const string UpdateSql = """
        UPDATE audiences
        SET image_key = @imageKey, updated_at = now()
        WHERE id = @id
        """;

    public async Task<string> ExecuteAsync(Guid audienceId, Stream file)
    {
        ArgumentNullException.ThrowIfNull(file);

        var transaction = await transactionFactory.BeginAsync();
        string? previousKey;
        string newKey;
        try
        {
            var current = await transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(CurrentSql, new { id = audienceId })
                ?? throw new AudienceNotFoundException(audienceId);

            previousKey = current.ImageKey;
            var saved = await imageStore.SaveAsync(file, $"audiences/{audienceId}");
            newKey = saved.Key;
            await UpdateAndCommitAsync(transaction, audienceId, previousKey, newKey);
        }
        finally
        {
            try
            {
                await transaction.DisposeAsync();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not dispose the image replacement transaction for audience {AudienceId}.", audienceId);
            }
        }

        if (previousKey is not null)
        {
            await TryDeleteAsync(audienceId, previousKey);
        }

        return newKey;
    }

    private async Task UpdateAndCommitAsync(IBestSecretTransaction transaction, Guid audienceId, string? previousKey, string newKey)
    {
        try
        {
            if (await transaction.ExecuteAsync(UpdateSql, new { id = audienceId, imageKey = newKey }) == 0)
            {
                throw new AudienceNotFoundException(audienceId);
            }
        }
        catch
        {
            await TryDeleteAsync(audienceId, newKey);
            throw;
        }

        try
        {
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            // A lost acknowledgement can leave the replacement committed. Reconcile the keys against the database before any deletion.
            logger.LogError(exception,
                "Image replacement commit outcome for audience {AudienceId} is unknown. Verify image keys {PreviousImageKey} and {NewImageKey} before cleanup.",
                audienceId, previousKey, newKey);
            throw;
        }
    }

    private async Task TryDeleteAsync(Guid audienceId, string imageKey)
    {
        try
        {
            await imageStore.DeleteAsync(imageKey);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Image cleanup for audience {AudienceId} failed. Retry deletion of image {ImageKey}.", audienceId, imageKey);
        }
    }
}
