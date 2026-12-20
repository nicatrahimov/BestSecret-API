using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Builders;

internal interface ICatalogSqlBuilder
{
    /// <summary>The filter conditions to append after <c>FromSql</c> and their parameters (values only, never SQL text).</summary>
    (string Where, Dictionary<string, object?> Parameters) BuildWhere(CatalogFilterModel filter);

    string OrderBy(CatalogFilterModel filter);
}
