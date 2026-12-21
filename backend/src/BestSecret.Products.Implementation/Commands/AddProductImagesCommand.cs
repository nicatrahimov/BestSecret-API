using BestSecret.Logging;
using System.Collections.Immutable;
using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class AddProductImagesCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore,
    IBestSecretLogger logger) : IAddProductImagesCommand
{
    private const string ProductExistsSql = "SELECT id FROM products WHERE id = @id FOR UPDATE";

    private const string NextSortOrderSql = "SELECT COALESCE(MAX(sort_order) + 1, 0) FROM product_images WHERE product_id = @productId";

    private const string InsertSql = """
        INSERT INTO product_images (id, product_id, sort_order, file_key, width, height)
        VALUES (@id, @productId, @sortOrder, @fileKey, @width, @height)
        """;

    public async Task<ImmutableList<ProductImageModel>> ExecuteAsync(Guid productId, ImmutableList<Stream> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        var transaction = await transactionFactory.BeginAsync();
        var saved = new List<StoredImageModel>();
        var committing = false;
        try
        {
            if (await transaction.QuerySingleOrDefaultAsync<Guid?>(ProductExistsSql, new { id = productId }) is null)
            {
                throw new ProductNotFoundException(productId);
            }

            foreach (var file in files)
            {
                saved.Add(await imageStore.SaveAsync(file, $"products/{productId}"));
            }

            var images = await InsertAsync(transaction, productId, saved);
            committing = true;
            await transaction.CommitAsync();
            return images;
        }
        catch (Exception exception) when (committing)
        {
            logger.LogError(exception, "Product {Id} image commit unknown. Check {Keys}.", productId, saved.Select(x => x.Key).ToArray());
            throw;
        }
        catch
        {
            foreach (var image in saved)
            {
                try
                {
                    await imageStore.DeleteAsync(image.Key);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "Retry image cleanup for {Key}.", image.Key);
                }
            }

            throw;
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
    }

    private async Task<ImmutableList<ProductImageModel>> InsertAsync(
        IBestSecretTransaction transaction, Guid productId, List<StoredImageModel> saved)
    {
        var sortOrder = await transaction.QuerySingleOrDefaultAsync<int>(NextSortOrderSql, new { productId });
        var images = ImmutableList.CreateBuilder<ProductImageModel>();
        foreach (var image in saved)
        {
            var id = Guid.CreateVersion7();
            await transaction.ExecuteAsync(InsertSql, new
            {
                id,
                productId,
                sortOrder,
                fileKey = image.Key,
                width = image.Width,
                height = image.Height
            });
            images.Add(new ProductImageModel(id, image.Key, null, null, image.Width, image.Height));
            sortOrder++;
        }

        return images.ToImmutable();
    }
}
