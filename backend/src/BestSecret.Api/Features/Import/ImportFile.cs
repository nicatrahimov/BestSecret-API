using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Api.DevSeed.Entries;

namespace BestSecret.Api.Features.Import;

internal sealed class ImportFile : IImportFile
{
    private readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<ImportInput> ReadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The catalog must be an object with categories and products arrays.");
        }

        var errors = ImmutableList.CreateBuilder<ImportItemResult>();
        var categories = ReadEntries<CategoryEntry>(document.RootElement, "categories", "category", errors);
        var products = ReadEntries<ProductEntry>(document.RootElement, "products", "product", errors);
        return new ImportInput(new CatalogFile(categories, products), errors.ToImmutable());
    }

    private ImmutableList<T> ReadEntries<T>(
        JsonElement root, string property, string kind, ImmutableList<ImportItemResult>.Builder errors) where T : class
    {
        if (!root.TryGetProperty(property, out var entries) || entries.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException($"The catalog requires a '{property}' array.");
        }

        var result = ImmutableList.CreateBuilder<T>();
        var index = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            index++;
            try
            {
                result.Add(entry.Deserialize<T>(_options) ?? throw new JsonException("An item cannot be null."));
            }
            catch (JsonException exception)
            {
                errors.Add(new ImportItemResult(kind, $"{property}[{index}]", "error", false, [exception.Message]));
            }
        }
        return result.ToImmutable();
    }

    public async Task<string> WriteReportAsync(string path, ImportReport report, CancellationToken cancellationToken)
    {
        var reportPath = Path.GetFullPath(path) + ".report.json";
        var tempPath = reportPath + "." + Guid.CreateVersion7() + ".tmp";
        try
        {
            await using (var file = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(file, report, _options, cancellationToken);
            }
            File.Move(tempPath, reportPath, overwrite: true);
            return reportPath;
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}
