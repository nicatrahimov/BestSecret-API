using System.Collections.Immutable;
using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class ReorderProductImagesCommand(IBestSecretTransactionFactory transactionFactory)
    : IReorderProductImagesCommand
{
    private const int MaxAltLength = 200;

    private const string ProductExistsSql = "SELECT id FROM products WHERE id = @id FOR UPDATE";

    private const string ImageIdsSql = "SELECT id FROM product_images WHERE product_id = @productId";

    private const string UpdateSql = """
        UPDATE product_images
        SET sort_order = @sortOrder, alt_az = @altAz, alt_en = @altEn
        WHERE id = @id AND product_id = @productId
        """;

    public async Task ExecuteAsync(Guid productId, ImmutableList<ProductImageOrderModel> images)
    {
        ArgumentNullException.ThrowIfNull(images);

        await using var transaction = await transactionFactory.BeginAsync();
        await transaction.LockCatalogAsync();

        if (await transaction.QuerySingleOrDefaultAsync<Guid?>(ProductExistsSql, new { id = productId }) is null)
        {
            throw new ProductNotFoundException(productId);
        }

        var existing = await transaction.QueryAsync<Guid>(ImageIdsSql, new { productId });
        var requested = images.Select(i => i.Id).ToList();
        if (requested.Count != existing.Count || !requested.ToHashSet().SetEquals(existing))
        {
            throw new ProductValidationException(new Dictionary<string, string[]>
            {
                ["images"] = ["The list must contain each of the product's images exactly once."]
            });
        }

        for (var index = 0; index < images.Count; index++)
        {
            await transaction.ExecuteAsync(UpdateSql, new
            {
                id = images[index].Id,
                productId,
                sortOrder = index,
                altAz = NormaliseAlt(images[index].AltAz),
                altEn = NormaliseAlt(images[index].AltEn)
            });
        }

        await transaction.CommitAsync();
    }

    private string? NormaliseAlt(string? alt)
    {
        var trimmed = alt?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length > MaxAltLength ? trimmed[..MaxAltLength] : trimmed;
    }
}
