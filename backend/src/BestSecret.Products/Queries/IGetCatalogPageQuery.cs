using BestSecret.Products.Models;

namespace BestSecret.Products.Queries;

public interface IGetCatalogPageQuery
{
    /// <summary>Returns one page of active products matching the filter. Unknown audience/category values give an empty page.</summary>
    Task<CatalogPageModel> QueryAsync(CatalogFilterModel filter);
}
