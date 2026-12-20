namespace BestSecret.Products.Models;

public sealed record ProductImageModel(Guid Id, string FileKey, string? AltAz, string? AltEn, int Width, int Height);
