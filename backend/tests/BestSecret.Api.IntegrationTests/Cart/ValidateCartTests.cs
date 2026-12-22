using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Cart;

public sealed class ValidateCartTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<Guid> VariantIdAsync(Guid productId)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT id FROM product_variants WHERE product_id = @id ORDER BY sort_order, id LIMIT 1", connection);
        command.Parameters.AddWithValue("id", productId);

        return (Guid)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task<Guid> CreateVariantAsync(string brand, string name, decimal price, decimal? sale, bool active = true, bool inStock = true)
    {
        var catalog = new TestCatalog(factory);
        var categoryId = await catalog.CategoryAsync("Cart " + name);
        var productId = await catalog.ProductAsync(brand, name, categoryId, price: price, sale: sale, active: active, inStock: inStock);

        return await VariantIdAsync(productId);
    }

    private async Task<HttpResponseMessage> PostAsync(object body)
    {
        _ = factory.Services;
        using var client = factory.CreateClient();

        return await client.PostAsJsonAsync("api/v1/cart/validate", body, TestContext.Current.CancellationToken);
    }

    private object Lines(params (Guid VariantId, int Quantity)[] lines) =>
        new { lines = lines.Select(l => new { variantId = l.VariantId, quantity = l.Quantity }).ToArray() };

    private async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    [Fact]
    public async Task Totals_match_spec_example()
    {
        var variantId = await CreateVariantAsync("Valentino", "Born in Roma", 250, 199);

        var response = await PostAsync(Lines((variantId, 2)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadAsync(response);
        var line = json.GetProperty("lines")[0];
        Assert.Equal("ok", line.GetProperty("status").GetString());
        Assert.Equal("Valentino", line.GetProperty("brand").GetString());
        Assert.Equal(398m, line.GetProperty("lineTotal").GetDecimal());
        Assert.Equal(500m, json.GetProperty("subtotal").GetDecimal());
        Assert.Equal(398m, json.GetProperty("total").GetDecimal());
        Assert.Equal(102m, json.GetProperty("savings").GetDecimal());
    }

    [Fact]
    public async Task Out_of_stock_and_unknown_lines_are_flagged_not_failed()
    {
        var okId = await CreateVariantAsync("Dior", "Cart Ok", 100, null);
        var outId = await CreateVariantAsync("Dior", "Cart Out", 80, null, inStock: false);

        var response = await PostAsync(Lines((okId, 1), (outId, 3), (Guid.NewGuid(), 1)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadAsync(response);
        var lines = json.GetProperty("lines");
        Assert.Equal(3, lines.GetArrayLength());
        Assert.Equal("ok", lines[0].GetProperty("status").GetString());
        Assert.Equal("outOfStock", lines[1].GetProperty("status").GetString());
        Assert.Equal("Dior", lines[1].GetProperty("brand").GetString());
        Assert.Equal(0m, lines[1].GetProperty("lineTotal").GetDecimal());
        Assert.Equal("notFound", lines[2].GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, lines[2].GetProperty("brand").ValueKind);
        Assert.Equal(0m, lines[2].GetProperty("lineTotal").GetDecimal());
        Assert.Equal(100m, json.GetProperty("subtotal").GetDecimal());
        Assert.Equal(100m, json.GetProperty("total").GetDecimal());
        Assert.Equal(0m, json.GetProperty("savings").GetDecimal());
    }

    [Fact]
    public async Task Duplicate_lines_are_merged_and_capped()
    {
        var variantId = await CreateVariantAsync("Chanel", "Cart Dup", 10, null);

        var response = await PostAsync(Lines((variantId, 60), (variantId, 60)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lines = (await ReadAsync(response)).GetProperty("lines");
        Assert.Equal(1, lines.GetArrayLength());
        Assert.Equal(99, lines[0].GetProperty("quantity").GetInt32());
        Assert.Equal(990m, lines[0].GetProperty("lineTotal").GetDecimal());
    }

    [Fact]
    public async Task Inactive_product_line_is_not_found()
    {
        var variantId = await CreateVariantAsync("Gucci", "Cart Inactive", 50, null, active: false);

        var response = await PostAsync(Lines((variantId, 1)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadAsync(response);
        var line = json.GetProperty("lines")[0];
        Assert.Equal("notFound", line.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, line.GetProperty("brand").ValueKind);
        Assert.Equal(0m, json.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Merged_cart_keeps_first_occurrence_order()
    {
        var first = await CreateVariantAsync("Dior", "First in cart", 20, null);
        var second = await CreateVariantAsync("Chanel", "Second in cart", 30, null);

        var response = await PostAsync(Lines((second, 2), (first, 4), (second, 3)));
        response.EnsureSuccessStatusCode();
        var lines = (await ReadAsync(response)).GetProperty("lines").EnumerateArray().ToList();

        Assert.Equal([second, first], lines.Select(line => line.GetProperty("variantId").GetGuid()));
        Assert.Equal([5, 4], lines.Select(line => line.GetProperty("quantity").GetInt32()));
    }

    [Fact]
    public async Task Invalid_requests_return_400()
    {
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(new { lines = Array.Empty<object>() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(Lines((id, 0)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(Lines((id, 100)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await PostAsync(Lines(Enumerable.Range(0, 101).Select(_ => (Guid.NewGuid(), 1)).ToArray()))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostRawAsync("""{"lines":[null]}""")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostRawAsync("{}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostRawAsync("""{"other":1}""")).StatusCode);
    }

    private async Task<HttpResponseMessage> PostRawAsync(string json)
    {
        _ = factory.Services;
        using var client = factory.CreateClient();
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        return await client.PostAsync("api/v1/cart/validate", content, TestContext.Current.CancellationToken);
    }
}
