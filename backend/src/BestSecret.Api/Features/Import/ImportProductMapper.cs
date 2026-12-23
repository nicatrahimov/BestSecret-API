using System.Collections.Immutable;
using BestSecret.Api.DevSeed.Entries;
using BestSecret.Common.Text;
using BestSecret.Products.Models;

namespace BestSecret.Api.Features.Import;

internal sealed class ImportProductMapper(ISlugGenerator slugs) : IImportProductMapper
{
    public SaveProductModel Map(
        ProductEntry entry, ImportCatalogState state, AdminProductModel? existing, ImmutableList<string>.Builder warnings)
    {
        var categoryIds = ImmutableList.CreateBuilder<Guid>();
        foreach (var key in entry.CategoryKeys ?? [])
        {
            if (state.Categories.TryGetValue(slugs.From(key, string.Empty), out var category))
            {
                categoryIds.Add(category.Id);
            }
            else
            {
                warnings.Add($"Unknown category: '{key}'.");
            }
        }

        var audienceIds = ImmutableList.CreateBuilder<Guid>();
        foreach (var code in entry.AudienceCodes ?? [])
        {
            if (state.Audiences.TryGetValue(code?.Trim() ?? string.Empty, out var id))
            {
                audienceIds.Add(id);
            }
            else
            {
                warnings.Add($"Unknown audience: '{code}'.");
            }
        }

        var variants = MapVariants(entry.Variants ?? [], existing?.Variants ?? [], warnings);
        var nameAz = entry.NameAz?.Trim() ?? string.Empty;
        var nameEn = entry.NameEn?.Trim() ?? string.Empty;
        var active = nameAz.Length > 0 && nameEn.Length > 0 && categoryIds.Count > 0 && audienceIds.Count > 0 && variants.Count > 0;
        if (!active)
        {
            warnings.Add("Incomplete product. Publishing requires both names, a category, an audience and a priced variant.");
        }

        return new SaveProductModel(entry.Brand?.Trim() ?? string.Empty, nameAz, nameEn, null, null,
            entry.DescriptionAz, entry.DescriptionEn, active && entry.IsActive != false, existing?.IsFeatured ?? entry.IsFeatured,
            existing?.IsBestSeller ?? entry.IsBestSeller, existing?.IsNew ?? entry.IsNew, existing?.SortOrder ?? 0,
            entry.ExternalRef.Trim(), [.. categoryIds.Distinct()], [.. audienceIds.Distinct()], variants)
        {
            AllowIncompleteImport = true
        };
    }

    private ImmutableList<SaveVariantModel> MapVariants(
        ImmutableList<VariantEntry> source, ImmutableList<ProductVariantModel> existing, ImmutableList<string>.Builder warnings)
    {
        var matched = new HashSet<Guid>();
        var variants = ImmutableList.CreateBuilder<SaveVariantModel>();
        var sourceSetsDefault = source.Any(entry => entry is { IsDefault: true } && ValidPrice(entry.Price));
        for (var index = 0; index < source.Count; index++)
        {
            var entry = source[index];
            if (entry is null || !ValidPrice(entry.Price))
            {
                warnings.Add($"Variant {index + 1} skipped because its regular price is missing or invalid.");
                continue;
            }

            var previous = existing.FirstOrDefault(row => !matched.Contains(row.Id) && SameVariant(row, entry));
            if (previous is not null)
            {
                matched.Add(previous.Id);
            }
            var sale = entry.SalePrice;
            if (sale is { } saleValue && (saleValue < 0 || saleValue >= entry.Price || decimal.Round(saleValue, 2) != saleValue))
            {
                warnings.Add($"Variant {index + 1} has an invalid sale price. The regular price was kept.");
                sale = null;
            }

            variants.Add(new SaveVariantModel(previous?.Id, entry.Volume, entry.ColorAz, entry.ColorEn, entry.ColorCode, entry.ColorHex,
                entry.Price, sale, entry.InStock, sourceSetsDefault ? entry.IsDefault : previous?.IsDefault == true));
        }
        return variants.ToImmutable();
    }

    private bool ValidPrice(decimal price) =>
        price is >= 0.01m and <= 99_999_999.99m && decimal.Round(price, 2) == price;

    private bool SameVariant(ProductVariantModel existing, VariantEntry input) =>
        SameText(existing.Volume, input.Volume) && SameText(existing.ColorCode, input.ColorCode) &&
        SameText(existing.ColorAz, input.ColorAz) && SameText(existing.ColorEn, input.ColorEn) && SameText(existing.ColorHex, input.ColorHex);

    private bool SameText(string? left, string? right) =>
        string.Equals(left?.Trim() ?? string.Empty, right?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
}
