using BestSecret.Common.Text;
using BestSecret.Logging;
using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands.Rows;
using BestSecret.Products.Implementation.Composers;
using BestSecret.Products.Implementation.Validators;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class SaveProductCommand(
    IBestSecretTransactionFactory transactionFactory,
    ISaveProductValidator validator,
    ISlugGenerator slugGenerator,
    IProductSearchTextComposer searchTextComposer,
    IImageStore imageStore,
    IBestSecretLogger logger) : ISaveProductCommand
{
    private const string ExistingProductSql = """
        SELECT p.slug_az AS "SlugAz", p.slug_en AS "SlugEn"
        FROM products p
        WHERE p.id = @id
        """;

    private const string ExistingVariantIdsSql = """
        SELECT v.id
        FROM product_variants v
        WHERE v.product_id = @productId
        """;

    private const string CategoriesSql = """
        SELECT c.id AS "Id", c.name_az AS "NameAz", c.name_en AS "NameEn",
               parent.name_az AS "ParentNameAz", parent.name_en AS "ParentNameEn"
        FROM categories c
        LEFT JOIN categories parent ON parent.id = c.parent_id
        WHERE c.id = ANY(@ids)
        """;

    private const string AudiencesSql = """
        SELECT a.id
        FROM audiences a
        WHERE a.id = ANY(@ids)
        """;

    private const string TakenSlugsSql = """
        SELECT p.slug_az AS "SlugAz", p.slug_en AS "SlugEn"
        FROM products p
        WHERE p.id <> @id AND (p.slug_az LIKE @slugAz || '%' OR p.slug_en LIKE @slugAz || '%'
               OR p.slug_az LIKE @slugEn || '%' OR p.slug_en LIKE @slugEn || '%')
        """;

    private const string ExternalRefTakenSql = """
        SELECT p.id
        FROM products p
        WHERE p.external_ref = @externalRef AND p.id <> @id
        """;

    private const string InsertProductSql = """
        INSERT INTO products (id, brand, name_az, name_en, slug_az, slug_en, description_az, description_en,
                              is_active, is_featured, is_best_seller, is_new, sort_order, search_text, external_ref)
        VALUES (@id, @brand, @nameAz, @nameEn, @slugAz, @slugEn, @descriptionAz, @descriptionEn,
                @isActive, @isFeatured, @isBestSeller, @isNew, @sortOrder, @searchText, @externalRef)
        """;

    private const string UpdateProductSql = """
        UPDATE products
        SET brand = @brand, name_az = @nameAz, name_en = @nameEn, slug_az = @slugAz, slug_en = @slugEn,
            description_az = @descriptionAz, description_en = @descriptionEn,
            is_active = @isActive, is_featured = @isFeatured, is_best_seller = @isBestSeller, is_new = @isNew,
            sort_order = @sortOrder, search_text = @searchText, external_ref = @externalRef, updated_at = now()
        WHERE id = @id
        """;

    private const string DeleteMissingVariantsSql = """
        DELETE FROM product_variants
        WHERE product_id = @productId AND NOT (id = ANY(@keepIds))
        """;

    // Clearing every default first means the partial unique index never sees two defaults.
    private const string ClearDefaultsSql = """
        UPDATE product_variants SET is_default = false WHERE product_id = @productId AND is_default
        """;

    private const string InsertVariantSql = """
        INSERT INTO product_variants (id, product_id, sort_order, volume, color_az, color_en, color_code, color_hex,
                                      price, sale_price, in_stock, is_default)
        VALUES (@id, @productId, @sortOrder, @volume, @colorAz, @colorEn, @colorCode, @colorHex,
                @price, @salePrice, @inStock, @isDefault)
        """;

    private const string UpdateVariantSql = """
        UPDATE product_variants
        SET sort_order = @sortOrder, volume = @volume, color_az = @colorAz, color_en = @colorEn,
            color_code = @colorCode, color_hex = @colorHex, price = @price, sale_price = @salePrice,
            in_stock = @inStock, is_default = @isDefault, updated_at = now()
        WHERE id = @id AND product_id = @productId
        """;

    private const string DeleteCategoryLinksSql = "DELETE FROM product_categories WHERE product_id = @productId";

    private const string DeleteAudienceLinksSql = "DELETE FROM product_audiences WHERE product_id = @productId";

    private const string InsertCategoryLinkSql = """
        INSERT INTO product_categories (product_id, category_id) VALUES (@productId, @linkId)
        """;

    private const string InsertAudienceLinkSql = """
        INSERT INTO product_audiences (product_id, audience_id) VALUES (@productId, @linkId)
        """;

    private const string RemoveImportedImagesSql = """
        DELETE FROM product_images WHERE product_id = @productId AND is_imported
        RETURNING file_key AS "FileKey"
        """;

    private const string NextImageOrderSql = """
        SELECT COALESCE(MAX(sort_order) + 1, 0) FROM product_images WHERE product_id = @productId
        """;

    private const string InsertImportedImageSql = """
        INSERT INTO product_images (id, product_id, sort_order, file_key, width, height, is_imported)
        VALUES (@id, @productId, @sortOrder, @fileKey, @width, @height, true)
        """;

    private const string UpdateImageUrlsSql = """
        UPDATE products SET import_image_urls = @urls WHERE id = @productId
        """;

    public async Task<Guid> ExecuteAsync(Guid? productId, SaveProductModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var id = productId ?? Guid.CreateVersion7();
        var categoryIds = (model.CategoryIds ?? []).Distinct().ToArray();
        var audienceIds = (model.AudienceIds ?? []).Distinct().ToArray();
        var brand = model.Brand?.Trim() ?? string.Empty;
        var nameAz = model.NameAz?.Trim() ?? string.Empty;
        var nameEn = model.NameEn?.Trim() ?? string.Empty;
        var externalRef = NullIfBlank(model.ExternalRef);

        await using var transaction = await transactionFactory.BeginAsync();
        await transaction.LockCatalogAsync();

        ExistingProductRow? existing = null;
        HashSet<Guid> existingVariantIds = [];
        if (productId is not null)
        {
            existing = await transaction.QuerySingleOrDefaultAsync<ExistingProductRow>(ExistingProductSql, new { id });
            if (existing is null)
            {
                throw new ProductNotFoundException(id);
            }

            existingVariantIds = (await transaction.QueryAsync<Guid>(ExistingVariantIdsSql, new { productId = id })).ToHashSet();
        }

        var dbErrors = validator.Validate(model);

        var categories = categoryIds.Length == 0
            ? []
            : await transaction.QueryAsync<CategoryRow>(CategoriesSql, new { ids = categoryIds });
        if (categories.Count != categoryIds.Length)
        {
            dbErrors["categoryIds"] = ["One or more categories do not exist."];
        }

        if (audienceIds.Length > 0)
        {
            var found = await transaction.QueryAsync<Guid>(AudiencesSql, new { ids = audienceIds });
            if (found.Count != audienceIds.Length)
            {
                dbErrors["audienceIds"] = ["One or more audiences do not exist."];
            }
        }

        var variantList = model.Variants ?? [];
        for (var i = 0; i < variantList.Count; i++)
        {
            if (variantList[i].Id is { } variantId && !existingVariantIds.Contains(variantId))
            {
                dbErrors[$"variants[{i}].id"] = ["Variant does not belong to this product."];
            }
        }

        var explicitSlugAz = string.IsNullOrWhiteSpace(model.SlugAz) ? null : slugGenerator.From(model.SlugAz, "product");
        var explicitSlugEn = string.IsNullOrWhiteSpace(model.SlugEn) ? null : slugGenerator.From(model.SlugEn, "product");
        var baseAz = explicitSlugAz ?? slugGenerator.From(FirstNonBlank(nameAz, nameEn, brand), "product");
        var baseEn = explicitSlugEn ?? slugGenerator.From(FirstNonBlank(nameEn, nameAz, brand), "product");
        var taken = await transaction.QueryAsync<SlugRow>(TakenSlugsSql, new { id, slugAz = baseAz, slugEn = baseEn });
        // Slugs are unique across both languages: product lookups match slug_az OR slug_en.
        var takenSlugs = taken.SelectMany(t => new[] { t.SlugAz, t.SlugEn }).ToHashSet();

        if (explicitSlugAz is not null && takenSlugs.Contains(explicitSlugAz))
        {
            dbErrors["slugAz"] = ["Slug is already used by another product."];
        }

        if (explicitSlugEn is not null && takenSlugs.Contains(explicitSlugEn))
        {
            dbErrors["slugEn"] = ["Slug is already used by another product."];
        }

        if (externalRef is not null
            && await transaction.QuerySingleOrDefaultAsync<Guid?>(ExternalRefTakenSql, new { id, externalRef }) is not null)
        {
            dbErrors["externalRef"] = ["External reference is already used by another product."];
        }

        if (dbErrors.Count > 0)
        {
            throw new ProductValidationException(dbErrors);
        }

        // Create: explicit slug or generated + made unique. Update: explicit slug or the stored one.
        var slugAz = existing is null
            ? explicitSlugAz ?? slugGenerator.MakeUnique(baseAz, takenSlugs)
            : explicitSlugAz ?? existing.SlugAz;
        var slugEn = existing is null
            ? explicitSlugEn ?? slugGenerator.MakeUnique(baseEn, baseEn == baseAz ? takenSlugs : new HashSet<string>(takenSlugs) { slugAz })
            : explicitSlugEn ?? existing.SlugEn;

        var searchText = searchTextComposer.Compose(new ProductSearchTextParts(
            brand,
            nameAz,
            nameEn,
            [.. variantList.Select(v => new SearchVariantPart(v.Volume, v.ColorAz, v.ColorEn, v.ColorCode))],
            [.. categories.Select(c => new SearchCategoryPart(c.NameAz, c.NameEn, c.ParentNameAz, c.ParentNameEn))]));

        var productParameters = new
        {
            id,
            brand,
            nameAz,
            nameEn,
            slugAz,
            slugEn,
            descriptionAz = NullIfBlank(model.DescriptionAz),
            descriptionEn = NullIfBlank(model.DescriptionEn),
            isActive = model.IsActive,
            isFeatured = model.IsFeatured,
            isBestSeller = model.IsBestSeller,
            isNew = model.IsNew,
            sortOrder = model.SortOrder,
            searchText,
            externalRef
        };
        await transaction.ExecuteAsync(existing is null ? InsertProductSql : UpdateProductSql, productParameters);

        await SaveVariantsAsync(transaction, id, model, existingVariantIds);

        await transaction.ExecuteAsync(DeleteCategoryLinksSql, new { productId = id });
        foreach (var categoryId in categoryIds)
        {
            await transaction.ExecuteAsync(InsertCategoryLinkSql, new { productId = id, linkId = categoryId });
        }

        await transaction.ExecuteAsync(DeleteAudienceLinksSql, new { productId = id });
        foreach (var audienceId in audienceIds)
        {
            await transaction.ExecuteAsync(InsertAudienceLinkSql, new { productId = id, linkId = audienceId });
        }

        if (model.ImportedImages is { } images)
        {
            await SaveImportedImagesAsync(transaction, id, images);
        }
        else
        {
            await transaction.CommitAsync();
        }

        return id;
    }

    private async Task SaveImportedImagesAsync(IBestSecretTransaction transaction, Guid productId, ImportedProductImages images)
    {
        if (images.Urls.Count != images.Files.Count)
        {
            throw new ProductValidationException(new Dictionary<string, string[]> { ["imageUrls"] = ["Every URL needs one downloaded file."] });
        }

        var oldKeys = await transaction.QueryAsync<string>(RemoveImportedImagesSql, new { productId });
        var sortOrder = await transaction.QuerySingleOrDefaultAsync<int>(NextImageOrderSql, new { productId });
        var created = new List<string>();
        var committing = false;
        try
        {
            foreach (var file in images.Files)
            {
                var stored = await imageStore.SaveAsync(file, $"products/{productId}");
                created.Add(stored.Key);
                await transaction.ExecuteAsync(InsertImportedImageSql, new
                {
                    id = Guid.CreateVersion7(),
                    productId,
                    sortOrder = sortOrder++,
                    fileKey = stored.Key,
                    width = stored.Width,
                    height = stored.Height
                });
            }
            await transaction.ExecuteAsync(UpdateImageUrlsSql, new { productId, urls = images.Urls.ToArray() });
            committing = true;
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            if (committing)
            {
                logger.LogError(exception, "Import commit unknown for product {ProductId}. Check images {Keys}.", productId, created.ToArray());
            }
            else
            {
                await DeleteImageFilesAsync(created);
            }
            throw;
        }

        await DeleteImageFilesAsync(oldKeys);
    }

    private async Task DeleteImageFilesAsync(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            try
            {
                await imageStore.DeleteAsync(key);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Retry image cleanup for {Key}.", key);
            }
        }
    }

    private async Task SaveVariantsAsync(
        IBestSecretTransaction transaction, Guid productId, SaveProductModel model, HashSet<Guid> existingVariantIds)
    {
        var keepIds = model.Variants.Where(v => v.Id is not null).Select(v => v.Id!.Value).ToArray();
        await transaction.ExecuteAsync(DeleteMissingVariantsSql, new { productId, keepIds });
        await transaction.ExecuteAsync(ClearDefaultsSql, new { productId });

        // With no explicit default, the first variant is the default.
        var defaultIndex = model.Variants.FindIndex(v => v.IsDefault);
        if (defaultIndex < 0)
        {
            defaultIndex = 0;
        }

        for (var i = 0; i < model.Variants.Count; i++)
        {
            var variant = model.Variants[i];
            var isUpdate = variant.Id is { } variantId && existingVariantIds.Contains(variantId);
            var affected = await transaction.ExecuteAsync(isUpdate ? UpdateVariantSql : InsertVariantSql, new
            {
                id = variant.Id ?? Guid.CreateVersion7(),
                productId,
                sortOrder = i,
                volume = NullIfBlank(variant.Volume),
                colorAz = NullIfBlank(variant.ColorAz),
                colorEn = NullIfBlank(variant.ColorEn),
                colorCode = NullIfBlank(variant.ColorCode),
                colorHex = NullIfBlank(variant.ColorHex),
                price = variant.Price,
                salePrice = variant.SalePrice,
                inStock = variant.InStock,
                isDefault = i == defaultIndex
            });
            if (isUpdate && affected != 1)
            {
                throw new ProductValidationException(new Dictionary<string, string[]> { ["variants"] = ["Variant no longer exists."] });
            }
        }
    }

    private string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private string FirstNonBlank(params string[] values) => values.FirstOrDefault(v => v.Length > 0) ?? string.Empty;
}
