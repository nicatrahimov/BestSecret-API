using BestSecret.Logging;
using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class DeleteProductImageCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore,
    IBestSecretLogger logger) : IDeleteProductImageCommand
{
    private const string DeleteSql = """
        DELETE FROM product_images
        WHERE id = @imageId AND product_id = @productId
        RETURNING file_key
        """;

    public async Task ExecuteAsync(Guid productId, Guid imageId)
    {
        string fileKey;
        var transaction = await transactionFactory.BeginAsync();
        try
        {
            fileKey = await transaction.QuerySingleOrDefaultAsync<string>(DeleteSql, new { imageId, productId })
                ?? throw new ProductImageNotFoundException(productId, imageId);

            try
            {
                await transaction.CommitAsync();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Deletion commit outcome unknown for {Key}.", fileKey);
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

        // Files go after the commit: a failed delete leaves orphan files, never a row pointing at missing files.
        try
        {
            await imageStore.DeleteAsync(fileKey);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Retry image cleanup for {Key}.", fileKey);
        }
    }
}
