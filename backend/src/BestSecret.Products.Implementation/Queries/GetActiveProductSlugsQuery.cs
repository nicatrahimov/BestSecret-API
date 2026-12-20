using System.Collections.Immutable;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class GetActiveProductSlugsQuery(IBestSecretQuery<ProductSlugsModel> query) : IGetActiveProductSlugsQuery
{
    private const string Sql = """
        SELECT p.slug_az AS "SlugAz",
               p.slug_en AS "SlugEn",
               p.updated_at AS "UpdatedAt"
        FROM products p
        WHERE p.is_active
        ORDER BY p.slug_az
        """;

    public Task<ImmutableList<ProductSlugsModel>> QueryAsync() => query.QueryAsync(Sql);
}
