using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record CartValidationModel(
    ImmutableList<CartLineResultModel> Lines,
    decimal Subtotal,
    decimal Total,
    decimal Savings);
