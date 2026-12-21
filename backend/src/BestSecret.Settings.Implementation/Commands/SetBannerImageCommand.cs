using BestSecret.Settings.Commands;
using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Commands.Rows;
using BestSecret.Logging;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Settings.Implementation.Commands;

internal sealed class SetBannerImageCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore,
    IBestSecretLogger logger) : ISetBannerImageCommand
{
    private const string CurrentSql = """
        SELECT b.image_key AS "ImageKey"
        FROM banners b
        WHERE b.id = @id
        FOR UPDATE
        """;

    private const string UpdateSql = """
        UPDATE banners
        SET image_key = @imageKey, updated_at = now()
        WHERE id = @id
        """;

    public async Task<string> ExecuteAsync(Guid bannerId, Stream file)
    {
        ArgumentNullException.ThrowIfNull(file);

        var transaction = await transactionFactory.BeginAsync();
        string? previousKey;
        string newKey;
        try
        {
            var current = await transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(CurrentSql, new { id = bannerId })
                ?? throw new BannerNotFoundException(bannerId);

            previousKey = current.ImageKey;
            var saved = await imageStore.SaveAsync(file, $"banners/{bannerId}");
            newKey = saved.Key;
            await UpdateAndCommitAsync(transaction, bannerId, previousKey, newKey);
        }
        finally
        {
            try
            {
                await transaction.DisposeAsync();
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not dispose the image replacement transaction for banner {BannerId}.", bannerId);
            }
        }

        if (previousKey is not null)
        {
            await TryDeleteAsync(bannerId, previousKey);
        }

        return newKey;
    }

    private async Task UpdateAndCommitAsync(IBestSecretTransaction transaction, Guid bannerId, string? previousKey, string newKey)
    {
        try
        {
            if (await transaction.ExecuteAsync(UpdateSql, new { id = bannerId, imageKey = newKey }) == 0)
            {
                throw new BannerNotFoundException(bannerId);
            }
        }
        catch
        {
            await TryDeleteAsync(bannerId, newKey);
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
                "Image replacement commit outcome for banner {BannerId} is unknown. Verify image keys {PreviousImageKey} and {NewImageKey} before cleanup.",
                bannerId, previousKey, newKey);
            throw;
        }
    }

    private async Task TryDeleteAsync(Guid bannerId, string imageKey)
    {
        try
        {
            await imageStore.DeleteAsync(imageKey);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Image cleanup for banner {BannerId} failed. Retry deletion of image {ImageKey}.", bannerId, imageKey);
        }
    }
}
