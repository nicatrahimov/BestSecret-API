using BestSecret.Api.Features.Admin.Categories.Requests;
using BestSecret.Api.Features.Admin.Categories.Responses;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Categories;

[ApiController]
[Authorize]
public sealed class AdminCategoriesController(
    IGetAdminCategoryTreeQuery getAdminCategoryTreeQuery,
    IGetAdminCategoryQuery getAdminCategoryQuery,
    ICreateCategoryCommand createCategoryCommand,
    IUpdateCategoryCommand updateCategoryCommand) : ControllerBase
{
    [HttpGet("api/v1/admin/categories")]
    public async Task<IActionResult> GetTree() => Ok(await getAdminCategoryTreeQuery.QueryAsync());

    [HttpGet("api/v1/admin/categories/{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var category = await getAdminCategoryQuery.QueryAsync(id);

        return category is null ? NotFound() : Ok(category);
    }

    [HttpPost("api/v1/admin/categories")]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
    {
        var id = await createCategoryCommand.ExecuteAsync(request.ToModel());

        return Created($"/api/v1/admin/categories/{id}", new CreatedCategoryResponse(id));
    }

    [HttpPut("api/v1/admin/categories/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCategoryRequest request)
    {
        await updateCategoryCommand.ExecuteAsync(id, request.ToModel());

        return NoContent();
    }
}
