namespace BestSecret.Products.Implementation.Commands.Rows;

internal sealed record ProductFlagsRow(string NameAz, string NameEn, int CategoryCount, int AudienceCount, bool HasDefaultVariant);
