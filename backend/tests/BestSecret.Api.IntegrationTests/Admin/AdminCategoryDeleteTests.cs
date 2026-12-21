using System.Collections.Immutable;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Models;
using SkiaSharp;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminCategoryDeleteTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string CategoriesUrl = "api/v1/admin/categories";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestCatalog Catalog => new(factory);

    private byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Blue);
        using var image = SKImage.FromBitmap(bitmap);

        return image.Encode(SKEncodedImageFormat.Png, 100).ToArray();
    }

    private async Task<HttpResponseMessage> UploadAsync(HttpClient client, Guid id, byte[] bytes, string field = "file")
    {
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), field, "image.png");

        return await client.PostAsync($"{CategoriesUrl}/{id}/image", form, Ct);
    }

    private string[] FilesOnDisk(Guid categoryId)
    {
        var folder = Path.Combine(factory.ImagesPath, "categories", categoryId.ToString());

        return Directory.Exists(folder) ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories) : [];
    }

    private async Task<JsonElement> AdminCategoryAsync(HttpClient client, Guid id) =>
        await client.GetFromJsonAsync<JsonElement>($"{CategoriesUrl}/{id}", Ct);

    private async Task<List<Guid>> CategoryIdsOfAsync(HttpClient client, Guid productId)
    {
        var product = await client.GetFromJsonAsync<JsonElement>($"api/v1/admin/products/{productId}", Ct);

        return [.. product.GetProperty("categoryIds").EnumerateArray().Select(e => e.GetGuid())];
    }

    private async Task<List<Guid>> AdminSearchAsync(HttpClient client, string q)
    {
        var page = await client.GetFromJsonAsync<JsonElement>($"api/v1/admin/products?q={q}", Ct);

        return [.. page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid())];
    }

    private async Task<Guid> ProductInAsync(string brand, string name, bool active, params Guid[] categories)
    {
        var audienceId = await Catalog.AudienceIdAsync("women");
        var variants = ImmutableList.Create(new SaveVariantModel(null, "100 ml", null, null, null, null, 100m, null, true, true));
        var model = new SaveProductModel(
            brand, name, name, null, null, null, null, active, false, false, false, 0, null,
            [.. categories], [audienceId], variants);

        return await Catalog.SaveProductAsync(null, model);
    }

    private async Task<JsonElement> PublicTreeAsync()
    {
        using var client = factory.CreateClient();

        return await client.GetFromJsonAsync<JsonElement>("api/v1/categories", Ct);
    }

    private async Task<JsonElement> RejectedErrorsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors");
    }

    [Fact]
    public async Task Delete_subcategory_moves_product_links_to_parent()
    {
        var parent = await Catalog.CategoryAsync("Del Parent");
        var sub = await Catalog.CategoryAsync("Del Sub", parent);
        var onlySub = await Catalog.ProductAsync("DelBrand", "Only Sub", sub);
        var both = await ProductInAsync("DelBrand", "Both", true, parent, sub);
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.DeleteAsync($"{CategoriesUrl}/{sub}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{CategoriesUrl}/{sub}", Ct)).StatusCode);
        Assert.Equal([parent], await CategoryIdsOfAsync(client, onlySub));
        Assert.Equal([parent], await CategoryIdsOfAsync(client, both));
    }

    [Fact]
    public async Task Delete_top_level_moves_children_up()
    {
        var existing = await Catalog.CategoryAsync("Up Existing");
        var parent = await Catalog.CategoryAsync("Up Parent");
        var first = await Catalog.CategoryAsync("Up First", parent);
        var second = await Catalog.CategoryAsync("Up Second", parent);
        await Catalog.ProductAsync("UpBrand", "In Child", first);
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.DeleteAsync($"{CategoriesUrl}/{parent}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var firstJson = await AdminCategoryAsync(client, first);
        var secondJson = await AdminCategoryAsync(client, second);
        Assert.Equal(JsonValueKind.Null, firstJson.GetProperty("parentId").ValueKind);
        Assert.Equal(JsonValueKind.Null, secondJson.GetProperty("parentId").ValueKind);
        var existingOrder = (await AdminCategoryAsync(client, existing)).GetProperty("sortOrder").GetInt32();
        Assert.True(firstJson.GetProperty("sortOrder").GetInt32() > existingOrder);
        Assert.True(secondJson.GetProperty("sortOrder").GetInt32() > firstJson.GetProperty("sortOrder").GetInt32());
        var topLevel = (await PublicTreeAsync()).EnumerateArray().Select(c => c.GetProperty("id").GetGuid()).ToList();
        Assert.DoesNotContain(parent, topLevel);
        Assert.True(topLevel.IndexOf(first) < topLevel.IndexOf(second));
        Assert.True(topLevel.IndexOf(existing) < topLevel.IndexOf(first));
    }

    [Fact]
    public async Task Delete_top_level_only_category_of_active_product_returns_409_with_count()
    {
        var category = await Catalog.CategoryAsync("Only Cat");
        var other = await Catalog.CategoryAsync("Other Cat");
        await Catalog.ProductAsync("OnlyBrand", "Sole One", category);
        await Catalog.ProductAsync("OnlyBrand", "Sole Two", category);
        await ProductInAsync("OnlyBrand", "Shared", true, category, other);
        await Catalog.ProductAsync("OnlyBrand", "Sole Draft", category, active: false);
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.DeleteAsync($"{CategoriesUrl}/{category}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal(2, body.GetProperty("productCount").GetInt32());
        Assert.Equal("The category is the only category of 2 active products.", body.GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{CategoriesUrl}/{category}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Delete_top_level_only_category_of_inactive_draft_is_allowed()
    {
        var category = await Catalog.CategoryAsync("Draft Only Cat");
        var draft = await Catalog.ProductAsync("DraftBrand", "Draft", category, active: false);
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.DeleteAsync($"{CategoriesUrl}/{category}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await CategoryIdsOfAsync(client, draft));
    }

    [Fact]
    public async Task Delete_top_level_removes_the_old_name_from_the_search_text_of_a_draft()
    {
        var category = await Catalog.CategoryAsync("Vanishingcategory");
        var draft = await Catalog.ProductAsync("VanishBrand", "Plain Draft", category, active: false);
        using var client = await factory.CreateAdminClientAsync();
        Assert.Contains(draft, await AdminSearchAsync(client, "vanishingcategory"));

        var response = await client.DeleteAsync($"{CategoriesUrl}/{category}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(draft, await AdminSearchAsync(client, "vanishingcategory"));
        Assert.Contains(draft, await AdminSearchAsync(client, "vanishbrand"));
    }

    [Fact]
    public async Task Delete_subcategory_makes_products_findable_by_the_parent_name_only()
    {
        var parent = await Catalog.CategoryAsync("Keepparentname");
        var sub = await Catalog.CategoryAsync("Lostsubname", parent);
        var product = await Catalog.ProductAsync("SubSearchBrand", "Plain", sub);
        using var client = await factory.CreateAdminClientAsync();
        Assert.Contains(product, await AdminSearchAsync(client, "lostsubname"));

        await client.DeleteAsync($"{CategoriesUrl}/{sub}", Ct);

        Assert.DoesNotContain(product, await AdminSearchAsync(client, "lostsubname"));
        Assert.Contains(product, await AdminSearchAsync(client, "keepparentname"));
    }

    [Fact]
    public async Task Delete_unknown_category_returns_404()
    {
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.DeleteAsync($"{CategoriesUrl}/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_removes_the_image_folder()
    {
        var category = await Catalog.CategoryAsync("Del With Image");
        using var client = await factory.CreateAdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await UploadAsync(client, category, Png(100, 100))).StatusCode);
        Assert.Equal(3, FilesOnDisk(category).Length);

        await client.DeleteAsync($"{CategoriesUrl}/{category}", Ct);

        Assert.Empty(FilesOnDisk(category));
    }

    [Fact]
    public async Task Reorder_siblings_changes_public_tree_order()
    {
        var parent = await Catalog.CategoryAsync("Order Parent");
        var a = await Catalog.CategoryAsync("Order A", parent);
        var b = await Catalog.CategoryAsync("Order B", parent);
        var c = await Catalog.CategoryAsync("Order C", parent);
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync($"{CategoriesUrl}/order", new { parentId = parent, orderedIds = new[] { c, a, b } }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var node = (await PublicTreeAsync()).EnumerateArray().Single(n => n.GetProperty("id").GetGuid() == parent);
        Assert.Equal([c, a, b], node.GetProperty("children").EnumerateArray().Select(n => n.GetProperty("id").GetGuid()));
        foreach (var (id, index) in new[] { c, a, b }.Select((id, index) => (id, index)))
        {
            Assert.Equal(index, (await AdminCategoryAsync(client, id)).GetProperty("sortOrder").GetInt32());
        }
    }

    [Fact]
    public async Task Reorder_top_level_with_null_parent_changes_public_tree_order()
    {
        await Catalog.CategoryAsync("Top Order Last");
        using var client = await factory.CreateAdminClientAsync();
        var adminTree = await client.GetFromJsonAsync<JsonElement>(CategoriesUrl, Ct);
        var current = adminTree.EnumerateArray().Select(n => n.GetProperty("id").GetGuid()).ToList();
        var reversed = Enumerable.Reverse(current).ToList();

        var response = await client.PutAsJsonAsync($"{CategoriesUrl}/order", new { parentId = (Guid?)null, orderedIds = reversed }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = (await client.GetFromJsonAsync<JsonElement>(CategoriesUrl, Ct)).EnumerateArray().Select(n => n.GetProperty("id").GetGuid()).ToList();
        Assert.Equal(reversed, after);
    }

    [Fact]
    public async Task Reorder_with_foreign_id_returns_400()
    {
        var parent = await Catalog.CategoryAsync("Foreign Parent");
        var a = await Catalog.CategoryAsync("Foreign A", parent);
        var stranger = await Catalog.CategoryAsync("Foreign Stranger");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(
            await client.PutAsJsonAsync($"{CategoriesUrl}/order", new { parentId = parent, orderedIds = new[] { a, stranger } }, Ct));

        Assert.True(errors.TryGetProperty("orderedIds", out _));
    }

    [Fact]
    public async Task Reorder_with_a_missing_child_returns_400()
    {
        var parent = await Catalog.CategoryAsync("Missing Parent");
        var a = await Catalog.CategoryAsync("Missing A", parent);
        await Catalog.CategoryAsync("Missing B", parent);
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(
            await client.PutAsJsonAsync($"{CategoriesUrl}/order", new { parentId = parent, orderedIds = new[] { a } }, Ct));

        Assert.True(errors.TryGetProperty("orderedIds", out _));
    }

    [Fact]
    public async Task Upload_category_image_sets_key_and_replacing_deletes_old_files()
    {
        var category = await Catalog.CategoryAsync("Image Cat");
        using var client = await factory.CreateAdminClientAsync();

        var first = await UploadAsync(client, category, Png(500, 500));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstKey = (await first.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("imageKey").GetString()!;
        Assert.StartsWith($"categories/{category}/", firstKey);
        Assert.Equal(firstKey, (await AdminCategoryAsync(client, category)).GetProperty("imageKey").GetString());
        Assert.Equal(3, FilesOnDisk(category).Length);
        Assert.All(FilesOnDisk(category), f => Assert.Contains(Path.GetFileName(firstKey), f));

        var second = await UploadAsync(client, category, Png(300, 300));

        var secondKey = (await second.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("imageKey").GetString()!;
        Assert.NotEqual(firstKey, secondKey);
        Assert.Equal(secondKey, (await AdminCategoryAsync(client, category)).GetProperty("imageKey").GetString());
        var files = FilesOnDisk(category);
        Assert.Equal(3, files.Length);
        Assert.All(files, f => Assert.Contains(Path.GetFileName(secondKey), f));
    }

    [Fact]
    public async Task Upload_without_a_file_returns_400_with_key_file()
    {
        var category = await Catalog.CategoryAsync("No File Cat");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(await UploadAsync(client, category, Png(10, 10), field: "other"));

        Assert.Equal("Upload exactly 1 file.", errors.GetProperty("file")[0].GetString());
    }

    [Fact]
    public async Task Upload_a_renamed_text_file_returns_400_and_changes_nothing()
    {
        var category = await Catalog.CategoryAsync("Text File Cat");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(await UploadAsync(client, category, "not an image"u8.ToArray()));

        Assert.Equal(["file"], errors.EnumerateObject().Select(error => error.Name));
        Assert.Empty(FilesOnDisk(category));
        Assert.Equal(JsonValueKind.Null, (await AdminCategoryAsync(client, category)).GetProperty("imageKey").ValueKind);
    }

    [Fact]
    public async Task Upload_for_unknown_category_returns_404_and_writes_nothing()
    {
        var id = Guid.NewGuid();
        using var client = await factory.CreateAdminClientAsync();

        var response = await UploadAsync(client, id, Png(10, 10));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(FilesOnDisk(id));
    }

    [Fact]
    public async Task Upload_an_11_mb_file_returns_400_with_key_file_and_changes_nothing()
    {
        var category = await Catalog.CategoryAsync("Big File Cat");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(await UploadAsync(client, category, new byte[11 * 1024 * 1024]));

        Assert.Equal("The file must be at most 10 MB.", errors.GetProperty("file")[0].GetString());
        Assert.Empty(FilesOnDisk(category));
        Assert.Equal(JsonValueKind.Null, (await AdminCategoryAsync(client, category)).GetProperty("imageKey").ValueKind);
    }

    [Fact]
    public async Task Upload_an_empty_file_returns_400_with_key_file_and_changes_nothing()
    {
        var category = await Catalog.CategoryAsync("Empty File Cat");
        using var client = await factory.CreateAdminClientAsync();
        var errors = await RejectedErrorsAsync(await UploadAsync(client, category, []));

        Assert.Equal("The file must be at most 10 MB.", errors.GetProperty("file")[0].GetString());
        Assert.Empty(FilesOnDisk(category));
        Assert.Equal(JsonValueKind.Null, (await AdminCategoryAsync(client, category)).GetProperty("imageKey").ValueKind);
    }

    [Theory]
    [InlineData("categories")]
    [InlineData("audiences")]
    [InlineData("banners")]
    public async Task Duplicate_file_parts_are_invalid(string resource)
    {
        using var client = await factory.CreateAdminClientAsync();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Png(32, 32)), "file", "first.png");
        form.Add(new ByteArrayContent(Png(32, 32)), "file", "second.png");
        var errors = await RejectedErrorsAsync(await client.PostAsync($"api/v1/admin/{resource}/{Guid.CreateVersion7()}/image", form, Ct));
        Assert.True(errors.TryGetProperty("file", out _));
    }

    [Fact]
    public async Task Concurrent_replacements_leave_only_current_files()
    {
        using var client = await factory.CreateAdminClientAsync();
        var id = await Catalog.CategoryAsync("Parallel replacements");
        var uploads = await Task.WhenAll(UploadAsync(client, id, Png(32, 32)), UploadAsync(client, id, Png(64, 64)));
        Assert.All(uploads, response => Assert.True(response.IsSuccessStatusCode));
        var key = (await AdminCategoryAsync(client, id)).GetProperty("imageKey").GetString()!;
        Assert.Equal(3, FilesOnDisk(id).Length);
        Assert.All(FilesOnDisk(id), path => Assert.Contains(Path.GetFileName(key), path));
    }

    [Fact]
    public async Task Concurrent_deletes_preserve_last_active_category()
    {
        using var client = await factory.CreateAdminClientAsync();
        var a = await Catalog.CategoryAsync("Parallel delete A");
        var b = await Catalog.CategoryAsync("Parallel delete B");
        var id = await ProductInAsync("Parallel", "Protected", true, a, b);
        var results = await Task.WhenAll(client.DeleteAsync($"{CategoriesUrl}/{a}", Ct), client.DeleteAsync($"{CategoriesUrl}/{b}", Ct));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Single(results, r => r.IsSuccessStatusCode);
        Assert.Single(await CategoryIdsOfAsync(client, id));
    }
}
