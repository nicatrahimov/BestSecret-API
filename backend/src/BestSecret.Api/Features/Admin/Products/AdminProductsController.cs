using BestSecret.Api.Features.Admin.Products.Requests;
using BestSecret.Products.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Products;

[ApiController]
[Authorize]
public sealed class AdminProductsController(
    IGetAdminProductPageQuery getAdminProductPageQuery,
    IGetAdminProductQuery getAdminProductQuery) : ControllerBase
{
    [HttpGet("api/v1/admin/products")]
    public async Task<IActionResult> GetPage([FromQuery] GetAdminProductsRequest request) =>
        Ok(await getAdminProductPageQuery.QueryAsync(request.ToFilter()));

    [HttpGet("api/v1/admin/products/{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var product = await getAdminProductQuery.QueryAsync(id);

        return product is null ? NotFound() : Ok(product);
    }
}
