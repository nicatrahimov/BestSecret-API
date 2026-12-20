using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using BestSecret.Products.Models;

namespace BestSecret.Api.Features.Cart.Requests;

public sealed record ValidateCartRequest : IValidatableObject
{
    [Required]
    [MinLength(1)]
    [MaxLength(100)]
    public List<ValidateCartLineRequest>? Lines { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines is not null && Lines.Contains(null!))
        {
            yield return new ValidationResult("Cart lines must not be null.", [nameof(Lines)]);
        }
    }

    public ImmutableList<CartLineModel> ToLines() =>
        (Lines ?? []).Select(l => new CartLineModel(l.VariantId, l.Quantity)).ToImmutableList();
}

public sealed record ValidateCartLineRequest
{
    public Guid VariantId { get; init; }

    [Range(1, 99)]
    public int Quantity { get; init; }
}
