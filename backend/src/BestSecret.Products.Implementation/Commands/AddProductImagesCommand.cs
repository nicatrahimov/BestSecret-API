using System.Collections.Immutable;
using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class AddProductImagesCommand(
    IBestSecretTransactionFactory transactionFactory,
    IImageStore imageStore) : IAddProductImagesCommand
{
    private const string ProductExistsSql = "SELECT id FROM products WHERE id = @id";

    private const string NextSortOrderSql = "SELECT COALESCE(MAX(sort_order) + 1, 0) FROM product_images WHERE product_id = @productId";

    private const string InsertSql = """
        INSERT INTO product_images (id, product_id, sort_order, file_key, width, height)
        VALUES (@id, @productId, @sortOrder, @fileKey, @width, @height)
        """;

    public async Task<ImmutableList<ProductImageModel>> ExecuteAsync(Guid productId, ImmutableList<Stream> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        await EnsureProductExistsAsync(productId);

        var saved = new List<StoredImageModel>();
        try
        {
            foreach (var file in files)
            {
                saved.Add(await imageStore.SaveAsync(file, $"products/{productId}"));
            }

            return await InsertAsync(productId, saved);
        }
        catch
        {
            foreach (var image in saved)
            {
                await imageStore.DeleteAsync(image.Key);
            }

            throw;
        }
    }

    private async Task EnsureProductExistsAsync(Guid productId)
    {
        await using var transaction = await transactionFactory.BeginAsync();
        if (await transaction.QuerySingleOrDefaultAsync<Guid?>(ProductExistsSql, new { id = productId }) is null)
        {
            throw new ProductNotFoundException(productId);
        }
    }

    private async Task<ImmutableList<ProductImageModel>> InsertAsync(Guid productId, List<StoredImageModel> saved)
    {
        await using var transaction = await transactionFactory.BeginAsync();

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

        await transaction.CommitAsync();

        return images.ToImmutable();
    }
}
