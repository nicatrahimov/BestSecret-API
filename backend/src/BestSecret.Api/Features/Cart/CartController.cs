using BestSecret.Api.Features.Cart.Requests;
using BestSecret.Products.Queries;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Cart;

[ApiController]
public sealed class CartController(IValidateCartQuery validateCartQuery) : ControllerBase
{
    [HttpPost("api/v1/cart/validate")]
    public async Task<IActionResult> Validate([FromBody] ValidateCartRequest request) =>
        Ok(await validateCartQuery.QueryAsync(request.ToLines()));
}
