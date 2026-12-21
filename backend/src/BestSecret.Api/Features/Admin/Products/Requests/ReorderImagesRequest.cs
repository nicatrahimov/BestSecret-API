using System.ComponentModel.DataAnnotations;
using BestSecret.Products.Models;

namespace BestSecret.Api.Features.Admin.Products.Requests;

/// <summary>One entry of the reorder body, which is an array of these in the desired order.</summary>
public sealed record ReorderImagesRequest
{
    [Required]
    public Guid? Id { get; init; }

    public string? AltAz { get; init; }

    public string? AltEn { get; init; }

    public ProductImageOrderModel ToModel() => new(Id ?? Guid.Empty, AltAz, AltEn);
}
