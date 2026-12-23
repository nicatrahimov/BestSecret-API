using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Common.Implementation.Text;
using BestSecret.Logging;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Products.Implementation.Commands.Rows;
using BestSecret.Products.Implementation.Composers;
using BestSecret.Products.Implementation.Validators;
using BestSecret.Products.Models;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class SaveProductCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _imageStore = Substitute.For<IImageStore>();
    private readonly Guid _categoryId = Guid.CreateVersion7();
    private readonly Guid _audienceId = Guid.CreateVersion7();
    private readonly SaveProductCommand _command;

    public SaveProductCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(1);
        _transaction.QueryAsync<Guid>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList<Guid>.Empty);
        _transaction.QueryAsync<SlugRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList<SlugRow>.Empty);
        FoundCategories(new CategoryRow(_categoryId, "Qadın", "Women", null, null));
        FoundAudiences(_audienceId);
        var searchTextBuilder = new SearchTextBuilder();
        _command = new SaveProductCommand(
            _transactionFactory, new SaveProductValidator(new ActiveProductRules()), new SlugGenerator(searchTextBuilder),
            new ProductSearchTextComposer(searchTextBuilder), _imageStore, Substitute.For<IBestSecretLogger>());
    }

    private void FoundCategories(params CategoryRow[] rows) =>
        _transaction.QueryAsync<CategoryRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(rows.ToImmutableList());

    private void FoundAudiences(params Guid[] ids) =>
        _transaction.QueryAsync<Guid>(Arg.Is<string>(sql => sql.Contains("FROM audiences")), Arg.Any<object?>())
            .Returns(ids.ToImmutableList());

    private void TakenSlugs(params SlugRow[] rows) =>
        _transaction.QueryAsync<SlugRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(rows.ToImmutableList());

    private void StoredProduct(string slugAz, string slugEn, params Guid[] variantIds)
    {
        _transaction.QuerySingleOrDefaultAsync<ExistingProductRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(new ExistingProductRow(slugAz, slugEn));
        _transaction.QueryAsync<Guid>(Arg.Is<string>(sql => sql.Contains("FROM product_variants")), Arg.Any<object?>())
            .Returns(variantIds.ToImmutableList());
    }

    private SaveVariantModel Variant(
        Guid? id = null, bool isDefault = false, decimal price = 100m, decimal? salePrice = null,
        string? volume = "50 ml", string? colorAz = null, string? colorEn = null, string? colorCode = null,
        string? colorHex = null) =>
        new(id, volume, colorAz, colorEn, colorCode, colorHex, price, salePrice, true, isDefault);

    private SaveProductModel Model(
        string brand = "Chanel", string nameAz = "Ətir", string nameEn = "Perfume",
        string? slugAz = null, string? slugEn = null, string? descriptionAz = null, string? descriptionEn = null,
        bool isActive = true, string? externalRef = null,
        ImmutableList<Guid>? categoryIds = null, ImmutableList<Guid>? audienceIds = null,
        ImmutableList<SaveVariantModel>? variants = null) =>
        new(brand, nameAz, nameEn, slugAz, slugEn, descriptionAz, descriptionEn, isActive, true, false, true, 7,
            externalRef, categoryIds ?? [_categoryId], audienceIds ?? [_audienceId], variants ?? [Variant()]);

    private List<(string Sql, JsonElement Parameters)> Executed() =>
        _transaction.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync))
            .Select(c => ((string)c.GetArguments()[0]!, JsonSerializer.SerializeToElement(c.GetArguments()[1])))
            .ToList();

    private List<JsonElement> ExecutedWith(string sqlFragment) =>
        Executed().Where(e => e.Sql.Contains(sqlFragment)).Select(e => e.Parameters).ToList();

    private JsonElement Product() =>
        Executed().Single(e => e.Sql.StartsWith("INSERT INTO products") || e.Sql.StartsWith("UPDATE products")).Parameters;

    private JsonElement QueryParameters(string sqlFragment)
    {
        var call = _transaction.ReceivedCalls().Single(c =>
            c.GetMethodInfo().Name is nameof(IBestSecretTransaction.QueryAsync)
                or nameof(IBestSecretTransaction.QuerySingleOrDefaultAsync)
            && ((string)c.GetArguments()[0]!).Contains(sqlFragment));

        return JsonSerializer.SerializeToElement(call.GetArguments()[1]);
    }

    private async Task<ProductValidationException> RejectedAsync(Guid? productId, SaveProductModel model)
    {
        var exception = await Assert.ThrowsAsync<ProductValidationException>(() => _command.ExecuteAsync(productId, model));
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();

        return exception;
    }

    [Fact]
    public async Task Create_inserts_the_product_and_commits_with_a_generated_id()
    {
        var id = await _command.ExecuteAsync(null, Model());

        Assert.NotEqual(Guid.Empty, id);
        Assert.StartsWith("INSERT INTO products", Executed().First().Sql);
        Assert.DoesNotContain(Executed(), e => e.Sql.StartsWith("UPDATE products"));
        Assert.Equal(id, Product().GetProperty("id").GetGuid());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task A_failed_imported_image_rolls_back_the_product_and_removes_only_the_new_file()
    {
        using var first = new MemoryStream([1]);
        using var second = new MemoryStream([2]);
        _transaction.QueryAsync<string>(Arg.Any<string>(), Arg.Any<object?>()).Returns(["products/old-image"]);
        _imageStore.SaveAsync(first, Arg.Any<string>()).Returns(new StoredImageModel("products/new-image", 2, 2));
        _imageStore.SaveAsync(second, Arg.Any<string>()).Returns(Task.FromException<StoredImageModel>(new IOException("Failed to store image.")));
        var model = Model() with
        {
            ImportedImages = new ImportedProductImages(["https://example.com/1", "https://example.com/2"], [first, second])
        };

        await Assert.ThrowsAsync<IOException>(() => _command.ExecuteAsync(null, model));

        await _transaction.DidNotReceive().CommitAsync();
        await _imageStore.Received(1).DeleteAsync("products/new-image");
        await _imageStore.DidNotReceive().DeleteAsync("products/old-image");
    }

    [Fact]
    public async Task Create_passes_flags_sort_order_and_trims_text()
    {
        await _command.ExecuteAsync(null, Model(
            brand: "  Chanel ", nameAz: " Ətir ", nameEn: " Perfume ", descriptionAz: "  Təsvir ", descriptionEn: "  ",
            externalRef: " ref-1 "));

        var product = Product();
        Assert.Equal("Chanel", product.GetProperty("brand").GetString());
        Assert.Equal("Ətir", product.GetProperty("nameAz").GetString());
        Assert.Equal("Perfume", product.GetProperty("nameEn").GetString());
        Assert.Equal("Təsvir", product.GetProperty("descriptionAz").GetString());
        Assert.Equal(JsonValueKind.Null, product.GetProperty("descriptionEn").ValueKind);
        Assert.Equal("ref-1", product.GetProperty("externalRef").GetString());
        Assert.True(product.GetProperty("isActive").GetBoolean());
        Assert.True(product.GetProperty("isFeatured").GetBoolean());
        Assert.False(product.GetProperty("isBestSeller").GetBoolean());
        Assert.True(product.GetProperty("isNew").GetBoolean());
        Assert.Equal(7, product.GetProperty("sortOrder").GetInt32());
    }

    [Fact]
    public async Task Blank_external_reference_is_stored_as_null_and_not_checked()
    {
        await _command.ExecuteAsync(null, Model(externalRef: "   "));

        Assert.Equal(JsonValueKind.Null, Product().GetProperty("externalRef").ValueKind);
        await _transaction.DidNotReceive().QuerySingleOrDefaultAsync<Guid?>(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Create_generates_slugs_from_the_names()
    {
        await _command.ExecuteAsync(null, Model(nameAz: "Kişi ətri", nameEn: "Men's perfume"));

        Assert.Equal("kisi-etri", Product().GetProperty("slugAz").GetString());
        Assert.Equal("mens-perfume", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Missing_azerbaijani_name_falls_back_to_the_english_name_for_both_slugs()
    {
        await _command.ExecuteAsync(null, Model(nameAz: "", nameEn: "Perfume", isActive: false));

        Assert.Equal("perfume", Product().GetProperty("slugAz").GetString());
        Assert.Equal("perfume", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Missing_english_name_falls_back_to_the_azerbaijani_name_for_both_slugs()
    {
        await _command.ExecuteAsync(null, Model(nameAz: "Ətir", nameEn: " ", isActive: false));

        Assert.Equal("etir", Product().GetProperty("slugAz").GetString());
        Assert.Equal("etir", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Explicit_slugs_are_normalized_and_used_instead_of_the_names()
    {
        await _command.ExecuteAsync(null, Model(slugAz: " Xüsusi Slug ", slugEn: "Special  Slug"));

        Assert.Equal("xususi-slug", Product().GetProperty("slugAz").GetString());
        Assert.Equal("special-slug", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Explicit_slug_of_one_language_leaves_the_other_generated()
    {
        await _command.ExecuteAsync(null, Model(slugAz: "my-slug"));

        Assert.Equal("my-slug", Product().GetProperty("slugAz").GetString());
        Assert.Equal("perfume", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Create_makes_a_taken_generated_slug_unique()
    {
        TakenSlugs(new SlugRow("etir", "perfume"), new SlugRow("etir-2", "perfume-2"));

        await _command.ExecuteAsync(null, Model());

        Assert.Equal("etir-3", Product().GetProperty("slugAz").GetString());
        Assert.Equal("perfume-3", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Generated_slug_is_unique_across_both_languages()
    {
        TakenSlugs(new SlugRow("azadliq", "libre"));

        await _command.ExecuteAsync(null, Model(nameAz: "Libre", nameEn: "Libre Intense"));

        Assert.Equal("libre-2", Product().GetProperty("slugAz").GetString());
        Assert.Equal("libre-intense", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task English_slug_avoids_the_azerbaijani_slug_chosen_in_the_same_call()
    {
        TakenSlugs(new SlugRow("a", "a"));

        await _command.ExecuteAsync(null, Model(nameAz: "A", nameEn: "A 2"));

        Assert.Equal("a-2", Product().GetProperty("slugAz").GetString());
        Assert.Equal("a-2-2", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Identical_names_share_the_same_free_slug()
    {
        await _command.ExecuteAsync(null, Model(nameAz: "Parfum", nameEn: "Parfum"));

        Assert.Equal("parfum", Product().GetProperty("slugAz").GetString());
        Assert.Equal("parfum", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Taken_slug_lookup_uses_the_base_slugs_and_excludes_the_product_itself()
    {
        var id = await _command.ExecuteAsync(null, Model());

        var parameters = QueryParameters("p.id <> @id AND (p.slug_az LIKE");
        Assert.Equal(id, parameters.GetProperty("id").GetGuid());
        Assert.Equal("etir", parameters.GetProperty("slugAz").GetString());
        Assert.Equal("perfume", parameters.GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Explicit_slug_that_is_taken_is_rejected()
    {
        TakenSlugs(new SlugRow("my-slug", "other"));

        var exception = await RejectedAsync(null, Model(slugAz: "my-slug"));

        Assert.Equal(["Slug is already used by another product."], exception.Errors["slugAz"]);
        Assert.DoesNotContain("slugEn", exception.Errors.Keys);
    }

    [Fact]
    public async Task Explicit_slug_taken_in_the_other_language_column_is_rejected()
    {
        TakenSlugs(new SlugRow("other", "shared-slug"));

        var exception = await RejectedAsync(null, Model(slugAz: "shared-slug", slugEn: "shared-slug"));

        Assert.Equal(["slugAz", "slugEn"], exception.Errors.Keys.Order());
    }

    [Fact]
    public async Task External_reference_used_by_another_product_is_rejected()
    {
        _transaction.QuerySingleOrDefaultAsync<Guid?>(Arg.Any<string>(), Arg.Any<object?>()).Returns(Guid.CreateVersion7());

        var exception = await RejectedAsync(null, Model(externalRef: "dup"));

        Assert.Equal(["External reference is already used by another product."], exception.Errors["externalRef"]);
        Assert.Equal("dup", QueryParameters("p.external_ref = @externalRef").GetProperty("externalRef").GetString());
    }

    [Fact]
    public async Task Unknown_categories_are_rejected()
    {
        FoundCategories();

        var exception = await RejectedAsync(null, Model());

        Assert.Equal(["One or more categories do not exist."], exception.Errors["categoryIds"]);
    }

    [Fact]
    public async Task Unknown_audiences_are_rejected()
    {
        FoundAudiences();

        var exception = await RejectedAsync(null, Model());

        Assert.Equal(["One or more audiences do not exist."], exception.Errors["audienceIds"]);
    }

    [Fact]
    public async Task Duplicate_category_and_audience_ids_are_counted_and_linked_once()
    {
        await _command.ExecuteAsync(null, Model(categoryIds: [_categoryId, _categoryId], audienceIds: [_audienceId, _audienceId]));

        Assert.Single(ExecutedWith("INSERT INTO product_categories"));
        Assert.Single(ExecutedWith("INSERT INTO product_audiences"));
    }

    [Fact]
    public async Task Categories_and_audiences_are_not_looked_up_when_none_are_given()
    {
        await _command.ExecuteAsync(null, Model(isActive: false, categoryIds: [], audienceIds: []));

        await _transaction.DidNotReceive().QueryAsync<CategoryRow>(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().QueryAsync<Guid>(
            Arg.Is<string>(sql => sql.Contains("FROM audiences")), Arg.Any<object?>());
        Assert.Empty(ExecutedWith("INSERT INTO product_categories"));
        Assert.Empty(ExecutedWith("INSERT INTO product_audiences"));
    }

    [Fact]
    public async Task Variant_id_on_create_does_not_belong_to_the_product()
    {
        var exception = await RejectedAsync(null, Model(variants: [Variant(), Variant(id: Guid.CreateVersion7())]));

        Assert.Equal(["Variant does not belong to this product."], exception.Errors["variants[1].id"]);
        Assert.DoesNotContain("variants[0].id", exception.Errors.Keys);
    }

    [Fact]
    public async Task Variant_id_of_another_product_is_rejected_on_update()
    {
        var productId = Guid.CreateVersion7();
        StoredProduct("old-az", "old-en", Guid.CreateVersion7());

        var exception = await RejectedAsync(productId, Model(variants: [Variant(id: Guid.CreateVersion7())]));

        Assert.Equal(["Variant does not belong to this product."], exception.Errors["variants[0].id"]);
    }

    [Fact]
    public async Task All_errors_are_reported_in_one_exception()
    {
        FoundCategories();
        FoundAudiences();
        TakenSlugs(new SlugRow("taken", "taken"));

        var exception = await RejectedAsync(null, Model(brand: "", slugAz: "taken", externalRef: "x"));

        Assert.Equal(["audienceIds", "brand", "categoryIds", "slugAz"], exception.Errors.Keys.Order());
    }

    [Fact]
    public async Task Missing_variant_list_is_a_validation_error_not_a_crash()
    {
        var exception = await RejectedAsync(null, Model() with { Variants = null! });

        Assert.Contains("variants", exception.Errors.Keys);
    }

    [Fact]
    public async Task Null_model_is_rejected()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _command.ExecuteAsync(null, null!));
    }

    [Fact]
    public async Task Update_of_a_missing_product_throws_not_found_before_validation()
    {
        var productId = Guid.CreateVersion7();
        _transaction.QuerySingleOrDefaultAsync<ExistingProductRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns((ExistingProductRow?)null);

        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _command.ExecuteAsync(productId, Model(brand: "")));

        Assert.Equal(productId, exception.ProductId);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Update_runs_an_update_with_the_given_id_and_commits()
    {
        var productId = Guid.CreateVersion7();
        StoredProduct("old-az", "old-en");

        var id = await _command.ExecuteAsync(productId, Model());

        Assert.Equal(productId, id);
        Assert.StartsWith("UPDATE products", Executed().First().Sql);
        Assert.DoesNotContain(Executed(), e => e.Sql.StartsWith("INSERT INTO products"));
        Assert.Equal(productId, Product().GetProperty("id").GetGuid());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Update_keeps_the_stored_slugs_even_when_the_generated_ones_are_taken()
    {
        StoredProduct("old-az", "old-en");
        TakenSlugs(new SlugRow("etir", "perfume"));

        await _command.ExecuteAsync(Guid.CreateVersion7(), Model());

        Assert.Equal("old-az", Product().GetProperty("slugAz").GetString());
        Assert.Equal("old-en", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Update_with_explicit_slug_replaces_only_that_stored_slug()
    {
        StoredProduct("old-az", "old-en");

        await _command.ExecuteAsync(Guid.CreateVersion7(), Model(slugEn: "New Slug"));

        Assert.Equal("old-az", Product().GetProperty("slugAz").GetString());
        Assert.Equal("new-slug", Product().GetProperty("slugEn").GetString());
    }

    [Fact]
    public async Task Update_rejects_an_explicit_slug_used_by_another_product()
    {
        StoredProduct("old-az", "old-en");
        TakenSlugs(new SlugRow("zzz", "my-slug"));

        var exception = await RejectedAsync(Guid.CreateVersion7(), Model(slugAz: "my-slug"));

        Assert.Contains("slugAz", exception.Errors.Keys);
    }

    [Fact]
    public async Task Update_excludes_itself_from_the_taken_slug_lookup()
    {
        var productId = Guid.CreateVersion7();
        StoredProduct("old-az", "old-en");

        await _command.ExecuteAsync(productId, Model());

        Assert.Equal(productId, QueryParameters("p.id <> @id AND (p.slug_az LIKE").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Variants_are_numbered_in_order_and_the_first_is_default_when_none_is_marked()
    {
        await _command.ExecuteAsync(null, Model(variants: [Variant(volume: "30 ml"), Variant(volume: "50 ml"), Variant(volume: "100 ml")]));

        var inserts = ExecutedWith("INSERT INTO product_variants");
        Assert.Equal([0, 1, 2], inserts.Select(p => p.GetProperty("sortOrder").GetInt32()));
        Assert.Equal(["30 ml", "50 ml", "100 ml"], inserts.Select(p => p.GetProperty("volume").GetString()));
        Assert.Equal([true, false, false], inserts.Select(p => p.GetProperty("isDefault").GetBoolean()));
    }

    [Fact]
    public async Task Marked_default_variant_is_the_only_default()
    {
        await _command.ExecuteAsync(null, Model(variants: [Variant(), Variant(isDefault: true), Variant()]));

        var inserts = ExecutedWith("INSERT INTO product_variants");
        Assert.Equal([false, true, false], inserts.Select(p => p.GetProperty("isDefault").GetBoolean()));
    }

    [Fact]
    public async Task Variant_values_are_trimmed_and_blank_ones_become_null()
    {
        await _command.ExecuteAsync(null, Model(variants:
        [
            Variant(price: 250m, salePrice: 199m, volume: " 50 ml ", colorAz: "  ", colorEn: " Red ", colorCode: "", colorHex: " #aabbcc ")
        ]));

        var variant = ExecutedWith("INSERT INTO product_variants").Single();
        Assert.Equal("50 ml", variant.GetProperty("volume").GetString());
        Assert.Equal(JsonValueKind.Null, variant.GetProperty("colorAz").ValueKind);
        Assert.Equal("Red", variant.GetProperty("colorEn").GetString());
        Assert.Equal(JsonValueKind.Null, variant.GetProperty("colorCode").ValueKind);
        Assert.Equal("#aabbcc", variant.GetProperty("colorHex").GetString());
        Assert.Equal(250m, variant.GetProperty("price").GetDecimal());
        Assert.Equal(199m, variant.GetProperty("salePrice").GetDecimal());
        Assert.True(variant.GetProperty("inStock").GetBoolean());
    }

    [Fact]
    public async Task Update_updates_known_variants_and_inserts_new_ones()
    {
        var productId = Guid.CreateVersion7();
        var known = Guid.CreateVersion7();
        var removed = Guid.CreateVersion7();
        StoredProduct("old-az", "old-en", known, removed);

        await _command.ExecuteAsync(productId, Model(variants: [Variant(id: known, volume: "30 ml"), Variant(volume: "50 ml")]));

        var updates = ExecutedWith("SET sort_order = @sortOrder, volume");
        var update = Assert.Single(updates);
        Assert.Equal(known, update.GetProperty("id").GetGuid());
        Assert.Equal(productId, update.GetProperty("productId").GetGuid());
        Assert.Equal(0, update.GetProperty("sortOrder").GetInt32());
        var insert = Assert.Single(ExecutedWith("INSERT INTO product_variants"));
        Assert.NotEqual(Guid.Empty, insert.GetProperty("id").GetGuid());
        Assert.Equal(1, insert.GetProperty("sortOrder").GetInt32());
        Assert.Equal("50 ml", insert.GetProperty("volume").GetString());
    }

    [Fact]
    public async Task Variants_missing_from_the_update_are_deleted_by_keeping_only_the_given_ids()
    {
        var known = Guid.CreateVersion7();
        StoredProduct("old-az", "old-en", known, Guid.CreateVersion7());

        await _command.ExecuteAsync(Guid.CreateVersion7(), Model(variants: [Variant(id: known), Variant()]));

        var keep = Assert.Single(ExecutedWith("DELETE FROM product_variants")).GetProperty("keepIds");
        Assert.Equal([known], keep.EnumerateArray().Select(e => e.GetGuid()));
    }

    [Fact]
    public async Task Defaults_are_cleared_before_variants_are_written()
    {
        await _command.ExecuteAsync(null, Model(variants: [Variant(), Variant()]));

        var sql = Executed().Select(e => e.Sql).ToList();
        var clear = sql.FindIndex(s => s.Contains("SET is_default = false"));
        Assert.True(clear > 0);
        Assert.True(clear < sql.FindIndex(s => s.StartsWith("INSERT INTO product_variants")));
        Assert.True(sql.FindIndex(s => s.StartsWith("DELETE FROM product_variants")) < clear);
    }

    [Fact]
    public async Task Links_are_replaced_after_the_variants_and_committed_last()
    {
        var secondCategory = Guid.CreateVersion7();
        FoundCategories(new CategoryRow(_categoryId, "Qadın", "Women", null, null), new CategoryRow(secondCategory, "Kişi", "Men", null, null));

        var id = await _command.ExecuteAsync(null, Model(categoryIds: [_categoryId, secondCategory]));

        var sql = Executed().Select(e => e.Sql).ToList();
        Assert.True(sql.FindIndex(s => s.StartsWith("INSERT INTO product_variants")) < sql.FindIndex(s => s.StartsWith("DELETE FROM product_categories")));
        Assert.True(sql.FindIndex(s => s.StartsWith("DELETE FROM product_categories")) < sql.FindIndex(s => s.StartsWith("INSERT INTO product_categories")));
        Assert.True(sql.FindLastIndex(s => s.StartsWith("INSERT INTO product_categories")) < sql.FindIndex(s => s.StartsWith("DELETE FROM product_audiences")));
        Assert.Equal(
            [_categoryId, secondCategory],
            ExecutedWith("INSERT INTO product_categories").Select(p => p.GetProperty("linkId").GetGuid()));
        Assert.Equal(
            [id],
            ExecutedWith("INSERT INTO product_audiences").Select(p => p.GetProperty("productId").GetGuid()).Distinct());
        Assert.Equal(
            [_audienceId],
            ExecutedWith("INSERT INTO product_audiences").Select(p => p.GetProperty("linkId").GetGuid()));
        Received.InOrder(() =>
        {
            _transaction.ExecuteAsync(Arg.Is<string>(s => s.StartsWith("INSERT INTO product_audiences")), Arg.Any<object?>());
            _transaction.CommitAsync();
        });
    }

    [Fact]
    public async Task Search_text_combines_brand_names_variants_and_category_names_normalized()
    {
        FoundCategories(new CategoryRow(_categoryId, "Qadın", "Women", "Ətirlər", "Perfumes"));

        await _command.ExecuteAsync(null, Model(variants:
        [
            Variant(volume: "50 ml", colorAz: "Qırmızı", colorEn: "Red", colorCode: "R1")
        ]));

        Assert.Equal(
            "chanel etir perfume 50 ml qirmizi red r1 qadin women etirler perfumes",
            Product().GetProperty("searchText").GetString());
    }

    [Fact]
    public async Task Lost_variant_update_aborts_save()
    {
        var known = Guid.CreateVersion7();
        StoredProduct("old-az", "old-en", known);
        _transaction.ExecuteAsync(Arg.Is<string>(s => s.Contains("SET sort_order = @sortOrder, volume")), Arg.Any<object?>()).Returns(0);
        var model = Model(variants: [Variant(id: known, volume: "30 ml")]);
        await Assert.ThrowsAsync<ProductValidationException>(() => _command.ExecuteAsync(Guid.CreateVersion7(), model));
        await _transaction.DidNotReceive().CommitAsync();
    }
}
