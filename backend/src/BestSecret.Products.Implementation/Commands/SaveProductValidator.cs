using System.Text.RegularExpressions;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Commands;

/// <summary>The checks that need no database. Keys are camelCase paths of the model.</summary>
internal static partial class SaveProductValidator
{
    public const int MaxBrandLength = 100;
    public const int MaxNameLength = 200;
    public const int MaxVariants = 50;
    public const decimal MaxPrice = 99_999_999.99m;

    public static Dictionary<string, string[]> Validate(SaveProductModel model)
    {
        var errors = new Dictionary<string, List<string>>();

        var brand = model.Brand?.Trim() ?? string.Empty;
        if (brand.Length == 0)
        {
            Add(errors, "brand", "Brand is required.");
        }
        else if (brand.Length > MaxBrandLength)
        {
            Add(errors, "brand", $"Brand must be at most {MaxBrandLength} characters.");
        }

        var nameAz = model.NameAz?.Trim() ?? string.Empty;
        var nameEn = model.NameEn?.Trim() ?? string.Empty;
        if (nameAz.Length == 0 && nameEn.Length == 0)
        {
            Add(errors, "nameAz", "At least one name is required.");
            Add(errors, "nameEn", "At least one name is required.");
        }

        if (nameAz.Length > MaxNameLength)
        {
            Add(errors, "nameAz", $"Name must be at most {MaxNameLength} characters.");
        }

        if (nameEn.Length > MaxNameLength)
        {
            Add(errors, "nameEn", $"Name must be at most {MaxNameLength} characters.");
        }

        if (model.IsActive)
        {
            if (nameAz.Length == 0)
            {
                Add(errors, "nameAz", "An active product needs both names.");
            }

            if (nameEn.Length == 0)
            {
                Add(errors, "nameEn", "An active product needs both names.");
            }

            if (model.CategoryIds is not { Count: > 0 })
            {
                Add(errors, "categoryIds", "An active product needs at least one category.");
            }

            if (model.AudienceIds is not { Count: > 0 })
            {
                Add(errors, "audienceIds", "An active product needs at least one audience.");
            }
        }

        ValidateVariants(errors, model);

        return errors.ToDictionary(e => e.Key, e => e.Value.ToArray());
    }

    private static void ValidateVariants(Dictionary<string, List<string>> errors, SaveProductModel model)
    {
        var variants = model.Variants;
        if (variants is not { Count: > 0 } || variants.Count > MaxVariants)
        {
            Add(errors, "variants", $"A product needs between 1 and {MaxVariants} variants.");
            if (variants is null)
            {
                return;
            }
        }

        if (variants.Count(v => v.IsDefault) > 1)
        {
            Add(errors, "variants", "At most one variant can be the default.");
        }

        var seenIds = new HashSet<Guid>();
        for (var i = 0; i < variants.Count; i++)
        {
            var variant = variants[i];
            var key = $"variants[{i}]";

            if (variant.Id is { } id && !seenIds.Add(id))
            {
                Add(errors, $"{key}.id", "Variant id is used more than once.");
            }

            var priceValid = false;
            if (variant.Price <= 0 || variant.Price > MaxPrice)
            {
                Add(errors, $"{key}.price", $"Price must be greater than 0 and at most {MaxPrice:0.00}.");
            }
            else if (!HasAtMostTwoDecimals(variant.Price))
            {
                Add(errors, $"{key}.price", "Price can have at most 2 decimals.");
            }
            else
            {
                priceValid = true;
            }

            if (variant.SalePrice is { } sale)
            {
                if (sale < 0)
                {
                    Add(errors, $"{key}.salePrice", "Sale price cannot be negative.");
                }
                else if (!HasAtMostTwoDecimals(sale))
                {
                    Add(errors, $"{key}.salePrice", "Sale price can have at most 2 decimals.");
                }
                else if (priceValid && sale >= variant.Price)
                {
                    Add(errors, $"{key}.salePrice", "Sale price must be lower than the price.");
                }
            }

            if (!string.IsNullOrWhiteSpace(variant.ColorHex) && !ColorHexPattern().IsMatch(variant.ColorHex.Trim()))
            {
                Add(errors, $"{key}.colorHex", "Color must look like #aabbcc.");
            }
        }
    }

    private static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    private static void Add(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var list))
        {
            errors[key] = list = [];
        }

        list.Add(message);
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorHexPattern();
}
