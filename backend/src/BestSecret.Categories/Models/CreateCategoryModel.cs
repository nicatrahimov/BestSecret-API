namespace BestSecret.Categories.Models;

public sealed record CreateCategoryModel(Guid? ParentId, string NameAz, string NameEn, int SortOrder, bool IsActive);
