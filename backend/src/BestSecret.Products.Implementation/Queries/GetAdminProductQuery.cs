using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class GetAdminProductQuery(
    IBestSecretSingleOrDefaultQuery<AdminProductRow> productQuery,
    IBestSecretQuery<ProductVariantRow> variantsQuery,
    IBestSecretQuery<ProductImageModel> imagesQuery,
    IBestSecretQuery<Guid> categoryIdsQuery,
    IBestSecretQuery<Guid> audienceIdsQuery,
    IAdminProductMapper mapper) : IGetAdminProductQuery
{
    private const string ProductSql = """
        SELECT p.id AS "Id",
               p.brand AS "Brand",
               p.name_az AS "NameAz",
               p.name_en AS "NameEn",
               p.slug_az AS "SlugAz",
               p.slug_en AS "SlugEn",
               p.description_az AS "DescriptionAz",
               p.description_en AS "DescriptionEn",
               p.is_active AS "IsActive",
               p.is_featured AS "IsFeatured",
               p.is_best_seller AS "IsBestSeller",
               p.is_new AS "IsNew",
               p.sort_order AS "SortOrder",
               p.external_ref AS "ExternalRef",
               p.updated_at AS "UpdatedAt"
        FROM products p
        WHERE p.id = @id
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

    private const string CategoryIdsSql = """
        SELECT pc.category_id
        FROM product_categories pc
        JOIN categories c ON c.id = pc.category_id
        WHERE pc.product_id = @id
        ORDER BY c.sort_order, c.id
        """;

    private const string AudienceIdsSql = """
        SELECT pa.audience_id
        FROM product_audiences pa
        JOIN audiences a ON a.id = pa.audience_id
        WHERE pa.product_id = @id
        ORDER BY a.sort_order, a.id
        """;

    public async Task<AdminProductModel?> QueryAsync(Guid id)
    {
        var parameters = new { id };
        var product = await productQuery.QueryAsync(ProductSql, parameters);
        if (product is null)
        {
            return null;
        }

        var variants = await variantsQuery.QueryAsync(VariantsSql, parameters);
        var images = await imagesQuery.QueryAsync(ImagesSql, parameters);
        var categoryIds = await categoryIdsQuery.QueryAsync(CategoryIdsSql, parameters);
        var audienceIds = await audienceIdsQuery.QueryAsync(AudienceIdsSql, parameters);

        return mapper.ToModel(product, variants, images, categoryIds, audienceIds);
    }
}
