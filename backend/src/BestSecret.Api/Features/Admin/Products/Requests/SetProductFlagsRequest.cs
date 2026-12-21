using BestSecret.Products.Models;

namespace BestSecret.Api.Features.Admin.Products.Requests;

public sealed record SetProductFlagsRequest
{
    public bool? IsActive { get; init; }

    public bool? IsFeatured { get; init; }

    public bool? IsBestSeller { get; init; }

    public bool? IsNew { get; init; }

    public ProductFlagsModel ToModel() => new(IsActive, IsFeatured, IsBestSeller, IsNew);
}
