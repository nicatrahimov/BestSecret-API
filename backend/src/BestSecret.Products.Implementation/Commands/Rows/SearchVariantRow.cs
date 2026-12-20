namespace BestSecret.Products.Implementation.Commands.Rows;

internal sealed record SearchVariantRow(
    Guid ProductId, string? Volume, string? ColorAz, string? ColorEn, string? ColorCode);
