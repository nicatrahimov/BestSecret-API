using BestSecret.Logging;
using BestSecret.Settings.Commands;
using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Commands.Rows;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Settings.Implementation.Commands;

internal sealed class DeleteBannerCommand(IBestSecretTransactionFactory factory, IImageStore store, IBestSecretLogger logger) : IDeleteBannerCommand
{
    private const string DeleteSql = """
        DELETE FROM banners WHERE id = @id RETURNING image_key AS "ImageKey"
        """;

    public async Task ExecuteAsync(Guid bannerId)
    {
        var folder = $"banners/{bannerId}";
        var transaction = await factory.BeginAsync();
        ImageKeyRow deleted;
        try
        {
            deleted = await transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(DeleteSql, new { id = bannerId })
                ?? throw new BannerNotFoundException(bannerId);
            try
            {
                await transaction.CommitAsync();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Banner deletion commit outcome is unknown for {Folder} with image {ImageKey}.", folder, deleted.ImageKey);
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
                logger.LogWarning(exception, "Could not dispose the deletion transaction for banner {BannerId}.", bannerId);
            }
        }

        try
        {
            await store.DeleteFolderAsync(folder);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Retry cleanup of banner folder {Folder} containing image {ImageKey}.", folder, deleted.ImageKey);
        }
    }
}
