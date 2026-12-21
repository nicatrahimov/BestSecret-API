using BestSecret.Logging;
using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class DeleteProductCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore,
    IBestSecretLogger logger) : IDeleteProductCommand
{
    // Variants, images and category/audience links go with the row (ON DELETE CASCADE).
    private const string DeleteSql = "DELETE FROM products WHERE id = @id";

    public async Task ExecuteAsync(Guid productId)
    {
        var transaction = await transactionFactory.BeginAsync();
        try
        {
            await transaction.LockCatalogAsync();
            if (await transaction.ExecuteAsync(DeleteSql, new { id = productId }) == 0)
            {
                throw new ProductNotFoundException(productId);
            }

            try
            {
                await transaction.CommitAsync();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Deletion commit outcome unknown for {Key}.", $"products/{productId}");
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
                logger.LogWarning(exception, "Could not dispose transaction for {OwnerId}.", productId);
            }
        }

        // Files go after the commit: a failed delete leaves orphan files, never a product without images.
        try
        {
            await imageStore.DeleteFolderAsync($"products/{productId}");
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Retry image cleanup for {Key}.", $"products/{productId}");
        }
    }
}
