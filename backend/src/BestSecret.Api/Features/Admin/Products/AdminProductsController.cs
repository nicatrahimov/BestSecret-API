using BestSecret.Api.Features.Admin.Products.Requests;
using BestSecret.Api.Features.Admin.Products.Responses;
using BestSecret.Products.Commands;
using BestSecret.Products.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Products;

[ApiController]
[Authorize]
public sealed class AdminProductsController(
    IGetAdminProductPageQuery getAdminProductPageQuery,
    IGetAdminProductQuery getAdminProductQuery,
    ISaveProductCommand saveProductCommand,
    ISetProductFlagsCommand setProductFlagsCommand,
    IDeleteProductCommand deleteProductCommand) : ControllerBase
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

    [HttpPost("api/v1/admin/products")]
    public async Task<IActionResult> Create([FromBody] SaveProductRequest request)
    {
        var id = await saveProductCommand.ExecuteAsync(null, request.ToModel());

        return Created($"/api/v1/admin/products/{id}", new CreatedProductResponse(id));
    }

    [HttpPut("api/v1/admin/products/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveProductRequest request)
    {
        await saveProductCommand.ExecuteAsync(id, request.ToModel());

        return NoContent();
    }

    [HttpPatch("api/v1/admin/products/{id:guid}/flags")]
    public async Task<IActionResult> SetFlags(Guid id, [FromBody] SetProductFlagsRequest request)
    {
        await setProductFlagsCommand.ExecuteAsync(id, request.ToModel());

        return NoContent();
    }

    [HttpDelete("api/v1/admin/products/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await deleteProductCommand.ExecuteAsync(id);

        return NoContent();
    }
}
