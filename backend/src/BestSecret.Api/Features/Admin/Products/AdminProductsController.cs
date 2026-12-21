using BestSecret.Api.Features.Admin.Products.Requests;
using BestSecret.Api.Features.Admin.Products.Responses;
using BestSecret.Api.Features.Admin.Shared;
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
    IDeleteProductCommand deleteProductCommand,
    IAddProductImagesCommand addProductImagesCommand,
    IReorderProductImagesCommand reorderProductImagesCommand,
    IDeleteProductImageCommand deleteProductImageCommand) : ControllerBase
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

    [HttpPost("api/v1/admin/products/{id:guid}/images")]
    [RequestSizeLimit(UploadLimits.MultiFileRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.MultiFileRequestBytes)]
    public async Task<IActionResult> UploadImages(Guid id, [FromForm] UploadImagesRequest request)
    {
        var streams = request.OpenStreams();
        try
        {
            return Ok(await addProductImagesCommand.ExecuteAsync(id, streams));
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }
        }
    }

    [HttpPut("api/v1/admin/products/{id:guid}/images/order")]
    public async Task<IActionResult> ReorderImages(Guid id, [FromBody] List<ReorderImagesRequest?> request)
    {
        await reorderProductImagesCommand.ExecuteAsync(id, [.. request.Select(i => (i ?? new ReorderImagesRequest()).ToModel())]);

        return NoContent();
    }

    [HttpDelete("api/v1/admin/products/{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId)
    {
        await deleteProductImageCommand.ExecuteAsync(id, imageId);

        return NoContent();
    }
}
