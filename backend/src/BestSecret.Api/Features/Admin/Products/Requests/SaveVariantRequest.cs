using System.ComponentModel.DataAnnotations;
using BestSecret.Products.Models;

namespace BestSecret.Api.Features.Admin.Products.Requests;

public sealed record SaveVariantRequest
{
    public Guid? Id { get; init; }

    [MaxLength(100)]
    public string? Volume { get; init; }

    [MaxLength(100)]
    public string? ColorAz { get; init; }

    [MaxLength(100)]
    public string? ColorEn { get; init; }

    [MaxLength(100)]
    public string? ColorCode { get; init; }

    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Color must look like #aabbcc.")]
    public string? ColorHex { get; init; }

    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal Price { get; init; }

    [Range(typeof(decimal), "0", "99999999.99")]
    public decimal? SalePrice { get; init; }

    public bool InStock { get; init; } = true;

    public bool IsDefault { get; init; }

    public SaveVariantModel ToModel() =>
        new(Id, Volume, ColorAz, ColorEn, ColorCode, ColorHex, Price, SalePrice, InStock, IsDefault);
}
