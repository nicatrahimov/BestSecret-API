using BestSecret.Products.Commands;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands.Rows;
using BestSecret.Products.Implementation.Validators;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class SetProductFlagsCommand(
    IBestSecretTransactionFactory transactionFactory,
    IActiveProductRules activeProductRules) : ISetProductFlagsCommand
{
    private const string ProductSql = """
        SELECT p.name_az AS "NameAz", p.name_en AS "NameEn",
               (SELECT count(*) FROM product_categories pc WHERE pc.product_id = p.id)::int AS "CategoryCount",
               (SELECT count(*) FROM product_audiences pa WHERE pa.product_id = p.id)::int AS "AudienceCount",
               EXISTS (SELECT 1 FROM product_variants v WHERE v.product_id = p.id AND v.is_default) AS "HasDefaultVariant"
        FROM products p
        WHERE p.id = @id
        """;

    private const string UpdateSql = """
        UPDATE products
        SET is_active = COALESCE(@isActive, is_active), is_featured = COALESCE(@isFeatured, is_featured),
            is_best_seller = COALESCE(@isBestSeller, is_best_seller), is_new = COALESCE(@isNew, is_new),
            updated_at = now()
        WHERE id = @id
        """;

    public async Task ExecuteAsync(Guid productId, ProductFlagsModel flags)
    {
        ArgumentNullException.ThrowIfNull(flags);

        await using var transaction = await transactionFactory.BeginAsync();
        await transaction.LockCatalogAsync();

        var product = await transaction.QuerySingleOrDefaultAsync<ProductFlagsRow>(ProductSql, new { id = productId })
            ?? throw new ProductNotFoundException(productId);

        if (flags.IsActive == true)
        {
            var violations = activeProductRules.Check(
                product.NameAz.Trim(), product.NameEn.Trim(), product.CategoryCount, product.AudienceCount);
            var errors = violations.GroupBy(v => v.Key).ToDictionary(g => g.Key, g => g.Select(v => v.Message).ToArray());
            if (!product.HasDefaultVariant)
            {
                errors["variants"] = ["An active product needs a priced variant."];
            }
            if (errors.Count > 0)
            {
                throw new ProductValidationException(errors);
            }
        }

        if (flags.IsActive is null && flags.IsFeatured is null && flags.IsBestSeller is null && flags.IsNew is null)
        {
            return;
        }

        await transaction.ExecuteAsync(UpdateSql, new
        {
            id = productId,
            isActive = flags.IsActive,
            isFeatured = flags.IsFeatured,
            isBestSeller = flags.IsBestSeller,
            isNew = flags.IsNew
        });
        await transaction.CommitAsync();
    }
}
