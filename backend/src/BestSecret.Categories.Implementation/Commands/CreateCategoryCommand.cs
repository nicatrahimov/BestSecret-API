using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Models;
using BestSecret.Common.Text;
using BestSecret.Sql.Transactions;

namespace BestSecret.Categories.Implementation.Commands;

internal sealed class CreateCategoryCommand(IBestSecretTransactionFactory transactionFactory) : ICreateCategoryCommand
{
    private const int MaxNameLength = 100;

    private const string ParentSql = """
        SELECT c.parent_id AS "ParentId"
        FROM categories c
        WHERE c.id = @parentId
        """;

    private const string TakenSlugsSql = """
        SELECT c.slug_az AS "SlugAz", c.slug_en AS "SlugEn"
        FROM categories c
        WHERE c.slug_az LIKE @slugAz || '%' OR c.slug_en LIKE @slugAz || '%'
           OR c.slug_az LIKE @slugEn || '%' OR c.slug_en LIKE @slugEn || '%'
        """;

    private const string InsertSql = """
        INSERT INTO categories (id, parent_id, sort_order, name_az, name_en, slug_az, slug_en, is_active)
        VALUES (@id, @parentId, @sortOrder, @nameAz, @nameEn, @slugAz, @slugEn, @isActive)
        """;

    public async Task<Guid> ExecuteAsync(CreateCategoryModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var errors = new Dictionary<string, string[]>();
        ValidateName(errors, "nameAz", model.NameAz);
        ValidateName(errors, "nameEn", model.NameEn);

        await using var transaction = await transactionFactory.BeginAsync();

        if (model.ParentId is { } parentId)
        {
            var parent = await transaction.QuerySingleOrDefaultAsync<ParentRow>(ParentSql, new { parentId });
            if (parent is null)
            {
                errors["parentId"] = ["Parent category does not exist."];
            }
            else if (parent.ParentId is not null)
            {
                errors["parentId"] = ["Categories can be nested at most two levels deep."];
            }
        }

        if (errors.Count > 0)
        {
            throw new CategoryValidationException(errors);
        }

        var baseAz = Slug.From(model.NameAz, "category");
        var baseEn = Slug.From(model.NameEn, "category");
        var taken = await transaction.QueryAsync<SlugRow>(TakenSlugsSql, new { slugAz = baseAz, slugEn = baseEn });

        // Slugs are unique across both languages: category lookups match slug_az OR slug_en.
        var takenSlugs = taken.SelectMany(t => new[] { t.SlugAz, t.SlugEn }).ToHashSet();
        var slugAz = Slug.MakeUnique(baseAz, takenSlugs);
        var slugEn = Slug.MakeUnique(baseEn, baseEn == baseAz ? takenSlugs : new HashSet<string>(takenSlugs) { slugAz });

        var id = Guid.CreateVersion7();
        await transaction.ExecuteAsync(InsertSql, new
        {
            id,
            parentId = model.ParentId,
            sortOrder = model.SortOrder,
            nameAz = model.NameAz.Trim(),
            nameEn = model.NameEn.Trim(),
            slugAz,
            slugEn,
            isActive = model.IsActive
        });
        await transaction.CommitAsync();

        return id;
    }

    private static void ValidateName(Dictionary<string, string[]> errors, string key, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            errors[key] = ["Name is required."];
        }
        else if (name.Trim().Length > MaxNameLength)
        {
            errors[key] = [$"Name must be at most {MaxNameLength} characters."];
        }
    }

    private sealed record ParentRow(Guid? ParentId);

    private sealed record SlugRow(string SlugAz, string SlugEn);
}
