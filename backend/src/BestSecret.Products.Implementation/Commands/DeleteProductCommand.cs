using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class DeleteProductCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore) : IDeleteProductCommand
{
    // Variants, images and category/audience links go with the row (ON DELETE CASCADE).
    private const string DeleteSql = "DELETE FROM products WHERE id = @id";

    public async Task ExecuteAsync(Guid productId)
    {
        await using (var transaction = await transactionFactory.BeginAsync())
        {
            if (await transaction.ExecuteAsync(DeleteSql, new { id = productId }) == 0)
            {
                throw new ProductNotFoundException(productId);
            }

            await transaction.CommitAsync();
        }

        // Files go after the commit: a failed delete leaves orphan files, never a product without images.
        await imageStore.DeleteFolderAsync($"products/{productId}");
    }
}
