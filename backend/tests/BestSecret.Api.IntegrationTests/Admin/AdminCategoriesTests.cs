using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminCategoriesTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string CategoriesUrl = "api/v1/admin/categories";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestCatalog Catalog => new(factory);

    private object Update(
        string nameAz, string nameEn, string slugAz, string slugEn, Guid? parentId = null, bool isActive = true) =>
        new { parentId, nameAz, nameEn, slugAz, slugEn, isActive };

    private async Task<JsonElement> GetAdminAsync(HttpClient client, Guid id) =>
        await client.GetFromJsonAsync<JsonElement>($"{CategoriesUrl}/{id}", Ct);

    private async Task<JsonElement> NodeAsync(HttpClient client, Guid id)
    {
        var tree = await client.GetFromJsonAsync<JsonElement>(CategoriesUrl, Ct);

        return Find(tree, id);
    }

    private JsonElement Find(JsonElement nodes, Guid id)
    {
        foreach (var node in nodes.EnumerateArray())
        {
            if (node.GetProperty("id").GetGuid() == id)
            {
                return node;
            }

            var inChild = node.GetProperty("children").EnumerateArray().Where(c => c.GetProperty("id").GetGuid() == id).ToList();
            if (inChild.Count > 0)
            {
                return inChild[0];
            }
        }

        throw new InvalidOperationException($"Category {id} is not in the tree.");
    }

    private async Task<JsonElement> RejectedErrorsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors");
    }

    private async Task<JsonElement> PublicProductsAsync(string query)
    {
        using var client = factory.CreateClient();

        return await client.GetFromJsonAsync<JsonElement>($"api/v1/products?{query}", Ct);
    }

    private List<string> Brands(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("brand").GetString()!).ToList();

    [Fact]
    public async Task Tree_includes_inactive_categories_with_counts()
    {
        var root = await Catalog.CategoryAsync("Tree Root");
        var hidden = await Catalog.CategoryAsync("Tree Hidden", root, active: false);
        await Catalog.ProductAsync("TreeBrand", "Active one", hidden);
        await Catalog.ProductAsync("TreeBrand", "Inactive one", hidden, active: false);
        using var client = await factory.CreateAdminClientAsync();

        var rootNode = await NodeAsync(client, root);

        var child = rootNode.GetProperty("children").EnumerateArray().Single();
        Assert.Equal(hidden, child.GetProperty("id").GetGuid());
        Assert.False(child.GetProperty("isActive").GetBoolean());
        Assert.Equal(root, child.GetProperty("parentId").GetGuid());
        Assert.Equal(2, child.GetProperty("productCount").GetInt32());
        Assert.Equal(2, rootNode.GetProperty("productCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, rootNode.GetProperty("parentId").ValueKind);
    }

    [Fact]
    public async Task Get_returns_the_category_or_404()
    {
        var id = await Catalog.CategoryAsync("Detail Cat", active: false);
        using var client = await factory.CreateAdminClientAsync();

        var json = await GetAdminAsync(client, id);

        Assert.Equal(("Detail Cat", "detail-cat", false), (json.GetProperty("nameEn").GetString(), json.GetProperty("slugEn").GetString(), json.GetProperty("isActive").GetBoolean()));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{CategoriesUrl}/{Guid.NewGuid()}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Create_appends_after_existing_siblings()
    {
        var parent = await Catalog.CategoryAsync("Append Parent");
        using var client = await factory.CreateAdminClientAsync();
        var ids = new List<Guid>();

        foreach (var name in new[] { "Append One", "Append Two", "Append Three" })
        {
            var response = await client.PostAsJsonAsync(CategoriesUrl, new { parentId = parent, nameAz = name, nameEn = name, isActive = true }, Ct);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var id = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
            Assert.Equal($"/{CategoriesUrl}/{id}", response.Headers.Location!.OriginalString);
            ids.Add(id);
        }

        var children = (await NodeAsync(client, parent)).GetProperty("children").EnumerateArray().ToList();
        Assert.Equal(ids, children.Select(c => c.GetProperty("id").GetGuid()));
        Assert.Equal([0, 1, 2], children.Select(c => c.GetProperty("sortOrder").GetInt32()));
    }

    [Fact]
    public async Task Create_with_invalid_name_returns_400_with_key()
    {
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(
            await client.PostAsJsonAsync(CategoriesUrl, new { nameAz = " ", nameEn = "Ok", isActive = true }, Ct));

        Assert.Equal("Name is required.", errors.GetProperty("nameAz")[0].GetString());
    }

    [Fact]
    public async Task Update_round_trips_and_unknown_id_returns_404()
    {
        var id = await Catalog.CategoryAsync("Round Trip");
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync($"{CategoriesUrl}/{id}", Update("Dövrə", "Cycle", "dovre", "cycle", isActive: false), Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var json = await GetAdminAsync(client, id);
        Assert.Equal(("Dövrə", "Cycle", "dovre", "cycle", false),
            (json.GetProperty("nameAz").GetString(), json.GetProperty("nameEn").GetString(), json.GetProperty("slugAz").GetString(),
             json.GetProperty("slugEn").GetString(), json.GetProperty("isActive").GetBoolean()));
        var missing = await client.PutAsJsonAsync($"{CategoriesUrl}/{Guid.NewGuid()}", Update("A", "B", "a", "b"), Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Update_with_a_slug_of_another_category_returns_400()
    {
        var other = await Catalog.CategoryAsync("Taken Slug Owner");
        var id = await Catalog.CategoryAsync("Slug Clash");
        using var client = await factory.CreateAdminClientAsync();
        var takenSlug = (await GetAdminAsync(client, other)).GetProperty("slugEn").GetString()!;

        var errors = await RejectedErrorsAsync(
            await client.PutAsJsonAsync($"{CategoriesUrl}/{id}", Update("Slug Clash", "Slug Clash", "slug-clash", takenSlug), Ct));

        Assert.Equal("This slug is already used.", errors.GetProperty("slugEn")[0].GetString());
        Assert.False(errors.TryGetProperty("slugAz", out _));
    }

    [Fact]
    public async Task Update_with_a_malformed_slug_returns_400()
    {
        var id = await Catalog.CategoryAsync("Bad Slug");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(
            await client.PutAsJsonAsync($"{CategoriesUrl}/{id}", Update("Bad Slug", "Bad Slug", "Bad Slug!", "bad-slug"), Ct));

        Assert.True(errors.TryGetProperty("slugAz", out _));
    }

    [Fact]
    public async Task Rename_rebuilds_product_search_text()
    {
        var category = await Catalog.CategoryAsync("Ətirlər");
        await Catalog.ProductAsync("RenameBrand", "Plain", category);
        using var client = await factory.CreateAdminClientAsync();
        Assert.Contains("RenameBrand", Brands(await PublicProductsAsync("q=etir")));

        var response = await client.PutAsJsonAsync($"{CategoriesUrl}/{category}", Update("Parfümlər", "Fragrances", "rename-parfumler", "rename-fragrances"), Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("RenameBrand", Brands(await PublicProductsAsync("q=parfum")));
        Assert.DoesNotContain("RenameBrand", Brands(await PublicProductsAsync("q=etir")));
    }

    [Fact]
    public async Task Moving_a_category_appends_it_after_the_new_siblings()
    {
        var target = await Catalog.CategoryAsync("Move Target");
        await Catalog.CategoryAsync("Move Existing", target);
        var moving = await Catalog.CategoryAsync("Move Me");
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync($"{CategoriesUrl}/{moving}", Update("Move Me", "Move Me", "move-me", "move-me", target), Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var children = (await NodeAsync(client, target)).GetProperty("children").EnumerateArray().ToList();
        Assert.Equal(["Move Existing", "Move Me"], children.Select(c => c.GetProperty("nameEn").GetString()));
        Assert.Equal([0, 1], children.Select(c => c.GetProperty("sortOrder").GetInt32()));
    }

    [Fact]
    public async Task Move_under_unknown_parent_returns_400()
    {
        var id = await Catalog.CategoryAsync("Orphan Move");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(
            await client.PutAsJsonAsync($"{CategoriesUrl}/{id}", Update("Orphan Move", "Orphan Move", "orphan-move", "orphan-move", Guid.NewGuid()), Ct));

        Assert.Equal("Parent category does not exist.", errors.GetProperty("parentId")[0].GetString());
    }

    [Fact]
    public async Task Move_under_itself_returns_400()
    {
        var id = await Catalog.CategoryAsync("Self Move");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(
            await client.PutAsJsonAsync($"{CategoriesUrl}/{id}", Update("Self Move", "Self Move", "self-move", "self-move", id), Ct));

        Assert.Equal("Categories can be at most two levels deep.", errors.GetProperty("parentId")[0].GetString());
    }

    [Fact]
    public async Task Move_under_own_child_returns_400()
    {
        var parent = await Catalog.CategoryAsync("Own Child Parent");
        var child = await Catalog.CategoryAsync("Own Child", parent);
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(await client.PutAsJsonAsync(
            $"{CategoriesUrl}/{parent}", Update("Own Child Parent", "Own Child Parent", "own-child-parent", "own-child-parent", child), Ct));

        Assert.Equal("Categories can be at most two levels deep.", errors.GetProperty("parentId")[0].GetString());
        Assert.Equal(JsonValueKind.Null, (await GetAdminAsync(client, parent)).GetProperty("parentId").ValueKind);
    }

    [Fact]
    public async Task Move_under_subcategory_returns_400()
    {
        var root = await Catalog.CategoryAsync("Third Root");
        var sub = await Catalog.CategoryAsync("Third Sub", root);
        var loose = await Catalog.CategoryAsync("Third Loose");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(await client.PutAsJsonAsync(
            $"{CategoriesUrl}/{loose}", Update("Third Loose", "Third Loose", "third-loose", "third-loose", sub), Ct));

        Assert.Equal("Categories can be at most two levels deep.", errors.GetProperty("parentId")[0].GetString());
    }

    [Fact]
    public async Task Parent_with_children_cannot_become_child_returns_400()
    {
        var parent = await Catalog.CategoryAsync("Busy Parent");
        await Catalog.CategoryAsync("Busy Child", parent);
        var other = await Catalog.CategoryAsync("Busy Other Root");
        using var client = await factory.CreateAdminClientAsync();

        var errors = await RejectedErrorsAsync(await client.PutAsJsonAsync(
            $"{CategoriesUrl}/{parent}", Update("Busy Parent", "Busy Parent", "busy-parent", "busy-parent", other), Ct));

        Assert.Equal("A category with subcategories cannot become a subcategory.", errors.GetProperty("parentId")[0].GetString());
    }

    [Fact]
    public async Task Edit_slug_then_public_category_filter_uses_new_slug()
    {
        var category = await Catalog.CategoryAsync("Slug Edit");
        await Catalog.ProductAsync("SlugEditBrand", "Plain", category);
        using var client = await factory.CreateAdminClientAsync();
        Assert.Equal(["SlugEditBrand"], Brands(await PublicProductsAsync("category=slug-edit")));

        var response = await client.PutAsJsonAsync($"{CategoriesUrl}/{category}", Update("Slug Edit", "Slug Edit", "yeni-slug-edit", "new-slug-edit"), Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["SlugEditBrand"], Brands(await PublicProductsAsync("category=new-slug-edit")));
        Assert.Equal(["SlugEditBrand"], Brands(await PublicProductsAsync("category=yeni-slug-edit")));
        Assert.Empty(Brands(await PublicProductsAsync("category=slug-edit")));
    }

    [Fact]
    public async Task Category_counts_exclude_inactive_products()
    {
        var category = await Catalog.CategoryAsync("Count Cat");
        await Catalog.ProductAsync("CountBrand", "One", category);
        await Catalog.ProductAsync("CountBrand", "Two", category);
        await Catalog.ProductAsync("CountBrand", "Draft", category, active: false);
        using var client = factory.CreateClient();

        var tree = await client.GetFromJsonAsync<JsonElement>("api/v1/categories", Ct);

        var node = tree.EnumerateArray().Single(c => c.GetProperty("nameEn").GetString() == "Count Cat");
        Assert.Equal(2, node.GetProperty("productCount").GetInt32());
    }

    [Theory]
    [InlineData("cycle")]
    [InlineData("create")]
    [InlineData("slug")]
    public async Task Competing_changes_allow_only_one_winner(string scenario)
    {
        using var client = await factory.CreateAdminClientAsync();
        var a = await Catalog.CategoryAsync($"Race {scenario} A");
        var b = await Catalog.CategoryAsync($"Race {scenario} B");
        var first = Update("First", "First", $"shared-{scenario}", $"first-{scenario}", scenario == "slug" ? null : b);
        var second = Update("Second", "Second", $"second-{scenario}", $"shared-{scenario}-en", a);
        var results = await Task.WhenAll(
            client.PutAsJsonAsync($"{CategoriesUrl}/{a}", first, Ct),
            scenario switch
            {
                "create" => client.PostAsJsonAsync(CategoriesUrl, second, Ct),
                "slug" => client.PutAsJsonAsync($"{CategoriesUrl}/{b}", Update("Other", "Other", "other-az", "shared-slug"), Ct),
                _ => client.PutAsJsonAsync($"{CategoriesUrl}/{b}", second, Ct)
            });
        Assert.Single(results, r => r.IsSuccessStatusCode);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.BadRequest);
    }
}
