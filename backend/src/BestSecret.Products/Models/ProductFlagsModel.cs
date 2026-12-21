namespace BestSecret.Products.Models;

/// <summary>Null leaves the flag unchanged.</summary>
public sealed record ProductFlagsModel(bool? IsActive, bool? IsFeatured, bool? IsBestSeller, bool? IsNew);
