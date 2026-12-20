using System.Collections.Immutable;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Models;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Products;

public sealed class SaveProductTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private readonly TestCatalog _catalog = new(factory);

    private static SaveVariantModel Variant(
        Guid? id = null, string? volume = "50 ml", decimal price = 80, decimal? sale = null, bool isDefault = false) =>
        new(id, volume, null, null, null, null, price, sale, true, isDefault);

    private async Task<SaveProductModel> ModelAsync(
        string nameEn = "Sauvage",
        bool active = true,
        bool withLinks = true,
        string? slugEn = null,
        params SaveVariantModel[] variants)
    {
        var category = withLinks ? ImmutableList.Create(await _catalog.CategoryAsync("Perfumes")) : [];
        var audience = withLinks ? ImmutableList.Create(await _catalog.AudienceIdAsync("men")) : [];

        return new SaveProductModel(
            "Dior", nameEn, nameEn, null, slugEn, null, null, active, false, false, false, 0, null,
            category, audience,
            variants.Length > 0
                ? [.. variants]
                : [Variant(volume: "100 ml", price: 100, isDefault: true), Variant(price: 70, sale: 60)]);
    }

    private async Task<List<T>> ReadAsync<T>(string sql, Func<NpgsqlDataReader, T> map, params (string, object)[] parameters)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var rows = new List<T>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            rows.Add(map(reader));
        }

        return rows;
    }

    private async Task<(string SlugAz, string SlugEn, string NameEn, string SearchText)> ProductRowAsync(Guid id) =>
        (await ReadAsync(
            "SELECT slug_az, slug_en, name_en, search_text FROM products WHERE id = @id",
            r => (r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3)),
            ("id", id)))[0];

    private Task<List<(Guid Id, bool IsDefault)>> VariantsAsync(Guid productId) =>
        ReadAsync(
            "SELECT id, is_default FROM product_variants WHERE product_id = @id ORDER BY sort_order",
            r => (r.GetGuid(0), r.GetBoolean(1)),
            ("id", productId));

    private async Task<long> CountAsync(string table, Guid productId) =>
        (await ReadAsync($"SELECT count(*) FROM {table} WHERE product_id = @id", r => r.GetInt64(0), ("id", productId)))[0];

    [Fact]
    public async Task Create_stores_product_variants_and_links_and_returns_id()
    {
        var id = await _catalog.SaveProductAsync(null, await ModelAsync());

        var variants = await VariantsAsync(id);
        Assert.Equal(2, variants.Count);
        Assert.Single(variants, v => v.IsDefault);
        Assert.Equal(1, await CountAsync("product_categories", id));
        Assert.Equal(1, await CountAsync("product_audiences", id));
        var row = await ProductRowAsync(id);
        Assert.Contains("perfumes", row.SearchText);
        Assert.Contains("100 ml", row.SearchText);
    }

    [Fact]
    public async Task First_variant_becomes_default_when_none_is_marked()
    {
        var model = await ModelAsync(variants: [Variant(price: 10), Variant(price: 20)]);

        var id = await _catalog.SaveProductAsync(null, model);

        var variants = await VariantsAsync(id);
        Assert.True(variants[0].IsDefault);
        Assert.False(variants[1].IsDefault);
    }

    [Fact]
    public async Task Missing_slug_is_generated_from_name_and_made_unique()
    {
        var first = await _catalog.SaveProductAsync(null, await ModelAsync("Sauvage Unique One"));
        var second = await _catalog.SaveProductAsync(null, await ModelAsync("Sauvage Unique One"));

        Assert.Equal("sauvage-unique-one", (await ProductRowAsync(first)).SlugEn);
        Assert.Equal("sauvage-unique-one-2", (await ProductRowAsync(second)).SlugEn);
    }

    [Fact]
    public async Task Update_keeps_slug_and_variant_ids_when_renamed()
    {
        var model = await ModelAsync("Sauvage Keep");
        var id = await _catalog.SaveProductAsync(null, model);
        var before = await VariantsAsync(id);
        var slug = (await ProductRowAsync(id)).SlugEn;

        var renamed = model with
        {
            NameEn = "Sauvage Keep Elixir",
            Variants = [Variant(before[0].Id, "100 ml", 100, null, true)]
        };
        await _catalog.SaveProductAsync(id, renamed);

        var row = await ProductRowAsync(id);
        Assert.Equal(slug, row.SlugEn);
        Assert.Equal("Sauvage Keep Elixir", row.NameEn);
        Assert.Contains("elixir", row.SearchText);
        var after = await VariantsAsync(id);
        Assert.Equal([before[0].Id], after.Select(v => v.Id));
        Assert.True(after[0].IsDefault);
    }

    [Fact]
    public async Task Update_can_move_default_to_another_existing_variant()
    {
        var model = await ModelAsync("Default Mover");
        var id = await _catalog.SaveProductAsync(null, model);
        var before = await VariantsAsync(id);

        await _catalog.SaveProductAsync(id, model with
        {
            Variants = [Variant(before[0].Id, "100 ml", 100), Variant(before[1].Id, "50 ml", 70, null, true)]
        });

        var after = await VariantsAsync(id);
        Assert.Equal([before[0].Id, before[1].Id], after.Select(v => v.Id));
        Assert.Equal([false, true], after.Select(v => v.IsDefault));
    }

    [Fact]
    public async Task Sale_price_equal_to_price_is_rejected()
    {
        var model = await ModelAsync(variants: [Variant(price: 50, sale: 50)]);

        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _catalog.SaveProductAsync(null, model));

        Assert.Contains("variants[0].salePrice", exception.Errors.Keys);
    }

    [Fact]
    public async Task Active_product_without_category_is_rejected()
    {
        var model = await ModelAsync("Draftable", withLinks: false);

        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _catalog.SaveProductAsync(null, model));
        Assert.Contains("categoryIds", exception.Errors.Keys);

        var id = await _catalog.SaveProductAsync(null, model with { IsActive = false });
        Assert.Equal(2, await CountAsync("product_variants", id));
    }

    [Fact]
    public async Task Two_default_variants_are_rejected()
    {
        var model = await ModelAsync(variants: [Variant(isDefault: true), Variant(isDefault: true)]);

        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _catalog.SaveProductAsync(null, model));

        Assert.Contains("variants", exception.Errors.Keys);
    }

    [Fact]
    public async Task Taken_explicit_slug_is_rejected()
    {
        await _catalog.SaveProductAsync(null, await ModelAsync("Taken Slug", slugEn: "taken-slug-x"));
        var model = await ModelAsync("Other", slugEn: "Taken Slug X");

        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _catalog.SaveProductAsync(null, model));

        Assert.Contains("slugEn", exception.Errors.Keys);
    }

    [Fact]
    public async Task Taken_external_ref_is_rejected()
    {
        await _catalog.SaveProductAsync(null, (await ModelAsync("Ref One")) with { ExternalRef = "sku-1" });
        var model = (await ModelAsync("Ref Two")) with { ExternalRef = "sku-1" };

        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _catalog.SaveProductAsync(null, model));

        Assert.Contains("externalRef", exception.Errors.Keys);
    }

    [Fact]
    public async Task Unknown_product_id_throws_not_found()
    {
        await Assert.ThrowsAsync<ProductNotFoundException>(
            async () => await _catalog.SaveProductAsync(Guid.CreateVersion7(), await ModelAsync("Ghost")));
    }

    [Fact]
    public async Task Failed_update_changes_nothing()
    {
        var model = await ModelAsync("Stable Name");
        var id = await _catalog.SaveProductAsync(null, model);
        var variantsBefore = await VariantsAsync(id);

        var broken = model with
        {
            NameEn = "Changed",
            CategoryIds = [Guid.CreateVersion7()],
            Variants = [Variant(variantsBefore[0].Id, "100 ml", 1, null, true)]
        };
        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _catalog.SaveProductAsync(id, broken));

        Assert.Contains("categoryIds", exception.Errors.Keys);
        Assert.Equal("Stable Name", (await ProductRowAsync(id)).NameEn);
        Assert.Equal(variantsBefore, await VariantsAsync(id));
        Assert.Equal(1, await CountAsync("product_categories", id));
    }

    [Fact]
    public async Task Slug_is_unique_across_languages()
    {
        var a = (await ModelAsync("Libre")) with { NameAz = "Azadlıq" };
        var b = (await ModelAsync("Libre Intense")) with { NameAz = "Libre" };

        var idA = await _catalog.SaveProductAsync(null, a);
        var idB = await _catalog.SaveProductAsync(null, b);

        var rowA = await ProductRowAsync(idA);
        var rowB = await ProductRowAsync(idB);
        Assert.Equal("libre", rowA.SlugEn);
        Assert.Equal("libre-2", rowB.SlugAz);
        Assert.Equal("libre-intense", rowB.SlugEn);
    }

    [Fact]
    public async Task Field_and_database_errors_are_reported_together()
    {
        var model = (await ModelAsync("Both Errors", variants: [Variant(price: 50, sale: 50)])) with { CategoryIds = [Guid.CreateVersion7()] };

        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _catalog.SaveProductAsync(null, model));

        Assert.Contains("variants[0].salePrice", exception.Errors.Keys);
        Assert.Contains("categoryIds", exception.Errors.Keys);
    }

    [Fact]
    public async Task Unknown_product_id_with_invalid_model_throws_not_found()
    {
        var model = (await ModelAsync("Ghost Invalid", variants: [Variant(price: 50, sale: 50)])) with { Brand = "" };

        await Assert.ThrowsAsync<ProductNotFoundException>(() => _catalog.SaveProductAsync(Guid.CreateVersion7(), model));
    }

    [Fact]
    public async Task Name_with_only_symbols_gets_fallback_slug()
    {
        var model = await ModelAsync("!!!");

        var id = await _catalog.SaveProductAsync(null, model);

        Assert.Equal("product", (await ProductRowAsync(id)).SlugEn);
    }
}
