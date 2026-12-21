namespace BestSecret.Products.Implementation.Commands.Rows;

internal sealed record SearchCategoryRow(
    Guid ProductId, string NameAz, string NameEn, string? ParentNameAz, string? ParentNameEn);
