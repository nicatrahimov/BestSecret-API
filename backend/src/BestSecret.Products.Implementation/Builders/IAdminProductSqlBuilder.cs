using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Builders;

internal interface IAdminProductSqlBuilder
{
    /// <summary>The SQL boolean expression that marks an incomplete inactive product (also used for the status filter).</summary>
    string NeedsAttentionExpression { get; }

    /// <summary>The filter conditions to append after <c>WHERE true</c> and their parameters (values only, never SQL text).</summary>
    (string Where, Dictionary<string, object?> Parameters) BuildWhere(AdminProductFilterModel filter);
}
