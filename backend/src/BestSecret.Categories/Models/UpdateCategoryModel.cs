namespace BestSecret.Categories.Models;

public sealed record UpdateCategoryModel(Guid? ParentId, string NameAz, string NameEn, string SlugAz, string SlugEn, bool IsActive);
