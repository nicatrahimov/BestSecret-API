using System.ComponentModel.DataAnnotations;

namespace BestSecret.Api.Features.Cart.Requests;

public sealed record ValidateCartLineRequest
{
    public Guid VariantId { get; init; }

    [Range(1, 99)]
    public int Quantity { get; init; }
}
