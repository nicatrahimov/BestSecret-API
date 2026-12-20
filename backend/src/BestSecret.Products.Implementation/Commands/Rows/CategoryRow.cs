namespace BestSecret.Products.Implementation.Commands.Rows;

internal sealed record CategoryRow(Guid Id, string NameAz, string NameEn, string? ParentNameAz, string? ParentNameEn);
