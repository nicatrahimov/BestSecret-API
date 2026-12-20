using BestSecret.Products.Models;

namespace BestSecret.Products.Queries;

public interface IGetProductBySlugQuery
{
    /// <summary>Finds an active product by its Azerbaijani or English slug, case-insensitively. Returns null when none matches.</summary>
    Task<ProductDetailModel?> QueryAsync(string slug);
}
