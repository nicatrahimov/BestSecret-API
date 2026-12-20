using BestSecret.Products.Models;

namespace BestSecret.Products.Queries;

public interface IGetAdminProductQuery
{
    /// <summary>The full editor model of a product, active or not. Returns null when the id is unknown.</summary>
    Task<AdminProductModel?> QueryAsync(Guid id);
}
