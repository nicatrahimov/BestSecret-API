using BestSecret.Api.Features.Products.Requests;
using BestSecret.Products.Queries;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Products;

[ApiController]
public sealed class ProductsController(IGetCatalogPageQuery getCatalogPageQuery) : ControllerBase
{
    [HttpGet("api/v1/products")]
    public async Task<IActionResult> GetPage([FromQuery] GetProductsRequest request) =>
        Ok(await getCatalogPageQuery.QueryAsync(request.ToFilter()));
}
