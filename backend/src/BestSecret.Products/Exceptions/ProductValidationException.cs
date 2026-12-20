namespace BestSecret.Products.Exceptions;

/// <summary>Keys are camelCase property paths of the model, e.g. <c>nameEn</c> or <c>variants[1].salePrice</c>.</summary>
public sealed class ProductValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("Product validation failed: " + string.Join(", ", errors.Keys))
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
