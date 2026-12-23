using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Categories.Models;
using BestSecret.Common.Text;
using BestSecret.Sql.Transactions;

namespace BestSecret.Categories.Implementation.Commands;

internal sealed class CreateCategoryCommand(
    IBestSecretTransactionFactory transactionFactory,
    ICreateCategoryValidator validator,
    ISlugGenerator slugGenerator) : ICreateCategoryCommand
{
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

    private const string ExistingImportSlugSql = """
        SELECT c.id FROM categories c WHERE c.slug_az = @slug OR c.slug_en = @slug
        """;

    private const string NextSortOrderSql = """
        SELECT COALESCE(MAX(c.sort_order) + 1, 0)
        FROM categories c
        WHERE c.parent_id IS NOT DISTINCT FROM @parentId::uuid
        """;

    private const string InsertSql = """
        INSERT INTO categories (id, parent_id, sort_order, name_az, name_en, slug_az, slug_en, is_active)
        VALUES (@id, @parentId, @sortOrder, @nameAz, @nameEn, @slugAz, @slugEn, @isActive)
        """;

    public async Task<Guid> ExecuteAsync(CreateCategoryModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var errors = validator.Validate(model);

        await using var transaction = await transactionFactory.BeginAsync();
        await transaction.LockCatalogAsync();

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

        var importSlug = model.ImportSlug is null ? null : slugGenerator.From(model.ImportSlug, "category");
        if (importSlug is not null &&
            await transaction.QuerySingleOrDefaultAsync<Guid?>(ExistingImportSlugSql, new { slug = importSlug }) is { } existing)
        {
            return existing;
        }

        var baseAz = importSlug ?? slugGenerator.From(model.NameAz, "category");
        var baseEn = importSlug ?? slugGenerator.From(model.NameEn, "category");
        var taken = await transaction.QueryAsync<SlugRow>(TakenSlugsSql, new { slugAz = baseAz, slugEn = baseEn });

        // Slugs are unique across both languages: category lookups match slug_az OR slug_en.
        var takenSlugs = taken.SelectMany(t => new[] { t.SlugAz, t.SlugEn }).ToHashSet();
        var slugAz = slugGenerator.MakeUnique(baseAz, takenSlugs);
        var slugEn = slugGenerator.MakeUnique(baseEn, baseEn == baseAz ? takenSlugs : new HashSet<string>(takenSlugs) { slugAz });

        var sortOrder = model.SortOrder
            ?? await transaction.QuerySingleOrDefaultAsync<int>(NextSortOrderSql, new { parentId = model.ParentId });

        var id = Guid.CreateVersion7();
        await transaction.ExecuteAsync(InsertSql, new
        {
            id,
            parentId = model.ParentId,
            sortOrder,
            nameAz = model.NameAz.Trim(),
            nameEn = model.NameEn.Trim(),
            slugAz,
            slugEn,
            isActive = model.IsActive
        });
        await transaction.CommitAsync();

        return id;
    }
}
