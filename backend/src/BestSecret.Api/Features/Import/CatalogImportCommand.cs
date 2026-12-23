using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Api.DevSeed.Entries;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Models;
using BestSecret.Common.Exceptions;
using BestSecret.Common.Text;
using BestSecret.Products.Commands;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Migrations;

namespace BestSecret.Api.Features.Import;

internal sealed class CatalogImportCommand(
    IImportFile file,
    IImportCatalogQuery catalogQuery,
    IDatabaseMigrator migrator,
    ISlugGenerator slugs,
    ICreateCategoryValidator categoryValidator,
    ICreateCategoryCommand createCategory,
    ISaveProductValidator productValidator,
    IGetAdminProductQuery adminProductQuery,
    ISaveProductCommand saveProduct,
    IImportProductMapper mapper,
    IImportImageAddressPolicy imagePolicy,
    IImportImageDownloader downloader) : ICatalogImportCommand
{
    public async Task<ImportReport> ExecuteAsync(string path, bool dryRun, CancellationToken cancellationToken)
    {
        var input = await file.ReadAsync(path, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (!dryRun)
        {
            migrator.Migrate();
        }

        var state = await catalogQuery.QueryAsync();
        var results = input.Errors.ToBuilder();
        var duplicateCategories = input.Catalog.Categories.GroupBy(entry => CategoryKey(entry.Key))
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
        foreach (var entry in input.Catalog.Categories.OrderBy(entry => !string.IsNullOrWhiteSpace(entry.ParentKey)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await ImportCategoryAsync(entry, state, duplicateCategories, dryRun));
        }

        var duplicateProducts = input.Catalog.Products.GroupBy(entry => entry.ExternalRef?.Trim() ?? string.Empty, StringComparer.Ordinal)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var entry in input.Catalog.Products)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await ImportProductAsync(entry, state, duplicateProducts, dryRun, cancellationToken));
        }

        return new ImportReport(dryRun, results.ToImmutable());
    }

    private async Task<ImportItemResult> ImportCategoryAsync(
        CategoryEntry entry, ImportCatalogState state, IReadOnlySet<string> duplicates, bool dryRun)
    {
        var key = CategoryKey(entry.Key);
        if (key.Length == 0 || duplicates.Contains(key))
        {
            return new ImportItemResult("category", entry.Key ?? string.Empty, "error", false, ["Category key is empty or duplicated after normalization."]);
        }

        if (state.Categories.ContainsKey(key))
        {
            return new ImportItemResult("category", key, "reused", false, []);
        }

        Guid? parentId = null;
        if (!string.IsNullOrWhiteSpace(entry.ParentKey))
        {
            if (!state.Categories.TryGetValue(CategoryKey(entry.ParentKey), out var parent) || parent.ParentId is not null)
            {
                return new ImportItemResult("category", key, "error", false, ["The parent must be an existing top-level category."]);
            }
            parentId = parent.Id;
        }

        var model = new CreateCategoryModel(parentId, entry.NameAz ?? string.Empty, entry.NameEn ?? string.Empty, null, true)
        {
            ImportSlug = key
        };
        var validation = categoryValidator.Validate(model);
        if (validation.Count > 0)
        {
            return new ImportItemResult("category", key, "error", false, Describe(validation));
        }

        try
        {
            var id = dryRun ? Guid.CreateVersion7() : await createCategory.ExecuteAsync(model);
            state.Categories[key] = new AdminCategoryNodeModel(id, parentId, model.NameAz, model.NameEn, key, key, null, true, 0, 0, []);
            return new ImportItemResult("category", key, "created", false, []);
        }
        catch (ValidationFailedException exception)
        {
            return new ImportItemResult("category", key, "error", false, Describe(exception.Errors));
        }
        catch (ConflictException exception)
        {
            return new ImportItemResult("category", key, "error", false, [exception.Message]);
        }
    }

    private async Task<ImportItemResult> ImportProductAsync(
        ProductEntry entry, ImportCatalogState state, IReadOnlySet<string> duplicates, bool dryRun, CancellationToken cancellationToken)
    {
        var key = entry.ExternalRef?.Trim() ?? string.Empty;
        if (key.Length is 0 or > 500 || duplicates.Contains(key))
        {
            return new ImportItemResult("product", key, "error", false, ["External reference must be unique in the file and contain 1–500 characters."]);
        }

        var messages = ImmutableList.CreateBuilder<string>();
        var files = ImmutableList.CreateBuilder<Stream>();
        try
        {
            var reference = state.Products.GetValueOrDefault(key);
            var existing = reference is null ? null : await adminProductQuery.QueryAsync(reference.Id);
            var model = mapper.Map(entry, state, existing, messages);
            var errors = productValidator.Validate(model);
            if (model.DescriptionAz?.Length > 5000 || model.DescriptionEn?.Length > 5000)
            {
                errors["descriptions"] = ["Descriptions must be at most 5000 characters."];
            }
            if (errors.Count > 0)
            {
                messages.AddRange(Describe(errors));
                return new ImportItemResult("product", key, "error", false, messages.ToImmutable());
            }

            var source = entry.ImageUrls ?? [];
            if (source.Count > 10)
            {
                throw new InvalidDataException("An import item may have at most 10 images.");
            }
            var urls = source.Select(imagePolicy.Parse).ToImmutableList();
            var normalizedUrls = urls.Select(url => url.AbsoluteUri).ToImmutableList();
            var oldUrls = reference?.ImageUrlsJson is { } json ? JsonSerializer.Deserialize<ImmutableList<string>>(json) ?? [] : [];
            if (!dryRun && !normalizedUrls.SequenceEqual(oldUrls))
            {
                foreach (var url in urls)
                {
                    files.Add(await downloader.DownloadAsync(url, cancellationToken));
                }
                model = model with { ImportedImages = new ImportedProductImages(normalizedUrls, files.ToImmutable()) };
            }

            if (!dryRun)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await saveProduct.ExecuteAsync(reference?.Id, model);
            }

            return new ImportItemResult("product", key, reference is null ? "created" : "updated", !model.IsActive, messages.ToImmutable());
        }
        catch (ValidationFailedException exception)
        {
            messages.AddRange(Describe(exception.Errors));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            messages.Add("Image download timed out.");
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or HttpRequestException or NotFoundException or ConflictException)
        {
            messages.Add(exception.Message);
        }
        finally
        {
            foreach (var stream in files)
            {
                await stream.DisposeAsync();
            }
        }

        return new ImportItemResult("product", key, "error", false, messages.ToImmutable());
    }

    private string CategoryKey(string? key) => slugs.From(key, string.Empty);

    private ImmutableList<string> Describe(IReadOnlyDictionary<string, string[]> errors) =>
        [.. errors.SelectMany(pair => pair.Value.Select(message => $"{pair.Key}: {message}"))];
}
