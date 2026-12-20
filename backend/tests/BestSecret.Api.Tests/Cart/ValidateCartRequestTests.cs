using System.ComponentModel.DataAnnotations;
using BestSecret.Api.Features.Cart.Requests;
using BestSecret.Products.Models;

namespace BestSecret.Api.Tests.Cart;

public sealed class ValidateCartRequestTests
{
    private IReadOnlyList<ValidationResult> Validate(ValidateCartRequest request) =>
        request.Validate(new ValidationContext(request)).ToList();

    [Fact]
    public void Null_line_gives_an_error_keyed_lines()
    {
        var request = new ValidateCartRequest { Lines = [new ValidateCartLineRequest { VariantId = Guid.NewGuid(), Quantity = 1 }, null!] };

        var error = Assert.Single(Validate(request));

        Assert.Equal("Cart lines must not be null.", error.ErrorMessage);
        Assert.Equal(["lines"], error.MemberNames);
    }

    [Fact]
    public void Lines_without_nulls_are_valid()
    {
        var request = new ValidateCartRequest { Lines = [new ValidateCartLineRequest { VariantId = Guid.NewGuid(), Quantity = 2 }] };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void Missing_lines_are_left_to_the_Required_attribute()
    {
        Assert.Empty(Validate(new ValidateCartRequest()));
    }

    [Fact]
    public void ToLines_maps_variant_ids_and_quantities_in_order()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var request = new ValidateCartRequest
        {
            Lines =
            [
                new ValidateCartLineRequest { VariantId = first, Quantity = 3 },
                new ValidateCartLineRequest { VariantId = second, Quantity = 1 }
            ]
        };

        Assert.Equal([new CartLineModel(first, 3), new CartLineModel(second, 1)], request.ToLines());
    }

    [Fact]
    public void ToLines_without_lines_is_empty()
    {
        Assert.Empty(new ValidateCartRequest().ToLines());
    }
}
