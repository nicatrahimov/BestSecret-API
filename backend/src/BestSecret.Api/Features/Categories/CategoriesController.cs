using BestSecret.Categories.Queries;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Categories;

[ApiController]
public sealed class CategoriesController(IGetActiveCategoryTreeQuery getActiveCategoryTreeQuery) : ControllerBase
{
    [HttpGet("api/v1/categories")]
    public async Task<IActionResult> GetTree() => Ok(await getActiveCategoryTreeQuery.QueryAsync());
}
