using System.Collections.Immutable;
using BestSecret.Common.Pricing;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class GetProductBySlugQuery(
    IBestSecretQuery<GetProductBySlugQuery.ProductRow> productQuery,
    IBestSecretQuery<GetProductBySlugQuery.VariantRow> variantsQuery,
    IBestSecretQuery<ProductImageModel> imagesQuery,
    IBestSecretQuery<ProductCategoryRefModel> categoriesQuery,
    IBestSecretQuery<string> audiencesQuery) : IGetProductBySlugQuery
{
    private const string ProductSql = """
        SELECT p.id AS "Id",
               p.slug_az AS "SlugAz",
               p.slug_en AS "SlugEn",
               p.brand AS "Brand",
               p.name_az AS "NameAz",
               p.name_en AS "NameEn",
               p.description_az AS "DescriptionAz",
               p.description_en AS "DescriptionEn",
               p.is_featured AS "IsFeatured",
               p.is_best_seller AS "IsBestSeller",
               p.is_new AS "IsNew"
        FROM products p
        WHERE p.is_active AND (p.slug_az = @slug OR p.slug_en = @slug)
        """;

    private const string VariantsSql = """
        SELECT v.id AS "Id",
               v.volume AS "Volume",
               v.color_az AS "ColorAz",
               v.color_en AS "ColorEn",
               v.color_code AS "ColorCode",
               v.color_hex AS "ColorHex",
               v.price AS "Price",
               v.sale_price AS "SalePrice",
               v.in_stock AS "InStock",
               v.is_default AS "IsDefault"
        FROM product_variants v
        WHERE v.product_id = @id
        ORDER BY v.sort_order, v.id
        """;

    private const string ImagesSql = """
        SELECT i.id AS "Id",
               i.file_key AS "FileKey",
               i.alt_az AS "AltAz",
               i.alt_en AS "AltEn",
               i.width AS "Width",
               i.height AS "Height"
        FROM product_images i
        WHERE i.product_id = @id
        ORDER BY i.sort_order, i.id
        """;

    private const string CategoriesSql = """
        SELECT c.id AS "Id",
               c.slug_az AS "SlugAz",
               c.slug_en AS "SlugEn",
               c.name_az AS "NameAz",
               c.name_en AS "NameEn"
        FROM product_categories pc
        JOIN categories c ON c.id = pc.category_id
        WHERE pc.product_id = @id AND c.is_active
          AND (c.parent_id IS NULL OR EXISTS (SELECT 1 FROM categories pp WHERE pp.id = c.parent_id AND pp.is_active))
        ORDER BY c.sort_order, c.name_az, c.id
        """;

    private const string AudiencesSql = """
        SELECT a.code
        FROM product_audiences pa
        JOIN audiences a ON a.id = pa.audience_id
        WHERE pa.product_id = @id
        ORDER BY a.sort_order
        """;

    internal sealed record ProductRow(
        Guid Id,
        string SlugAz,
        string SlugEn,
        string Brand,
        string NameAz,
        string NameEn,
        string? DescriptionAz,
        string? DescriptionEn,
        bool IsFeatured,
        bool IsBestSeller,
        bool IsNew);

    internal sealed record VariantRow(
        Guid Id,
        string? Volume,
        string? ColorAz,
        string? ColorEn,
        string? ColorCode,
        string? ColorHex,
        decimal Price,
        decimal? SalePrice,
        bool InStock,
        bool IsDefault);

    public async Task<ProductDetailModel?> QueryAsync(string slug)
    {
        var rows = await productQuery.QueryAsync(ProductSql, new { slug = slug.Trim().ToLowerInvariant() });
        var product = rows.FirstOrDefault();
        if (product is null)
        {
            return null;
        }

        var parameters = new { id = product.Id };
        var variants = await variantsQuery.QueryAsync(VariantsSql, parameters);
        var images = await imagesQuery.QueryAsync(ImagesSql, parameters);
        var categories = await categoriesQuery.QueryAsync(CategoriesSql, parameters);
        var audiences = await audiencesQuery.QueryAsync(AudiencesSql, parameters);

        return new ProductDetailModel(
            product.Id, product.SlugAz, product.SlugEn, product.Brand, product.NameAz, product.NameEn,
            product.DescriptionAz, product.DescriptionEn, product.IsFeatured, product.IsBestSeller, product.IsNew,
            variants.Select(v => new ProductVariantModel(
                v.Id, v.Volume, v.ColorAz, v.ColorEn, v.ColorCode, v.ColorHex, v.Price, v.SalePrice,
                Price.DiscountPercent(v.Price, v.SalePrice), v.InStock, v.IsDefault)).ToImmutableList(),
            images,
            categories,
            audiences);
    }
}
