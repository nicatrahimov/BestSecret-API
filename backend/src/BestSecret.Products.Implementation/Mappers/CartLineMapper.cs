using BestSecret.Common.Pricing;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal sealed class CartLineMapper(IPriceCalculator priceCalculator) : ICartLineMapper
{
    public CartLineResultModel ToResult(CartLineModel line, CartVariantRow row)
    {
        var status = row.InStock ? CartLineStatus.Ok : CartLineStatus.OutOfStock;
        var lineTotal = row.InStock ? priceCalculator.Effective(row.Price, row.SalePrice) * line.Quantity : 0m;

        return new CartLineResultModel(
            line.VariantId, line.Quantity, status, row.ProductId, row.SlugAz, row.SlugEn, row.Brand, row.NameAz,
            row.NameEn, row.ImageKey, row.Volume, row.ColorAz, row.ColorEn, row.ColorCode, row.Price, row.SalePrice,
            priceCalculator.DiscountPercent(row.Price, row.SalePrice), lineTotal);
    }

    public CartLineResultModel NotFound(CartLineModel line) =>
        new(line.VariantId, line.Quantity, CartLineStatus.NotFound, null, null, null, null, null, null, null, null,
            null, null, null, null, null, 0, 0m);
}
