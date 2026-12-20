using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class DeleteProductImageCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore) : IDeleteProductImageCommand
{
    private const string DeleteSql = """
        DELETE FROM product_images
        WHERE id = @imageId AND product_id = @productId
        RETURNING file_key
        """;

    public async Task ExecuteAsync(Guid productId, Guid imageId)
    {
        string fileKey;
        await using (var transaction = await transactionFactory.BeginAsync())
        {
            fileKey = await transaction.QuerySingleOrDefaultAsync<string>(DeleteSql, new { imageId, productId })
                ?? throw new ProductImageNotFoundException(productId, imageId);

            await transaction.CommitAsync();
        }

        // Files go after the commit: a failed delete leaves orphan files, never a row pointing at missing files.
        await imageStore.DeleteAsync(fileKey);
    }
}
