using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Commands;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminProductImagesTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string ProductsUrl = "api/v1/admin/products";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Green);
        using var image = SKImage.FromBitmap(bitmap);

        return image.Encode(SKEncodedImageFormat.Png, 100).ToArray();
    }

    private MultipartFormDataContent Form(params (string FileName, byte[] Bytes)[] files)
    {
        var form = new MultipartFormDataContent();
        foreach (var (fileName, bytes) in files)
        {
            form.Add(new ByteArrayContent(bytes), "files", fileName);
        }

        return form;
    }

    private async Task<Guid> NewProductAsync(string name)
    {
        var catalog = new TestCatalog(factory);

        return await catalog.ProductAsync("ImgBrand", name, await catalog.CategoryAsync($"{name} Cat"));
    }

    private string[] FilesOnDisk(Guid productId)
    {
        var folder = Path.Combine(factory.ImagesPath, "products", productId.ToString());

        return Directory.Exists(folder) ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories) : [];
    }

    private async Task<JsonElement> UploadAsync(HttpClient client, Guid productId, params (string FileName, byte[] Bytes)[] files)
    {
        using var form = Form(files);
        var response = await client.PostAsync($"{ProductsUrl}/{productId}/images", form, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private async Task<JsonElement> PublicDetailAsync(HttpClient client, Guid productId)
    {
        var admin = await client.GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{productId}", Ct);
        var slug = admin.GetProperty("slugEn").GetString();

        return await client.GetFromJsonAsync<JsonElement>($"api/v1/products/by-slug/{slug}", Ct);
    }

    private async Task<int> RowCountAsync(HttpClient client, Guid productId) =>
        (await PublicDetailAsync(client, productId)).GetProperty("images").GetArrayLength();

    private async Task AssertFilesErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        var errors = JsonDocument.Parse(body).RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("files", out _));
    }

    [Fact]
    public async Task Replacing_imported_images_keeps_uploaded_images_and_publishes_the_new_file()
    {
        var id = await NewProductAsync("Imported Photos");
        using var client = await factory.CreateAdminClientAsync();
        var uploaded = await UploadAsync(client, id, ("manual.png", Png(500, 400)));
        var manualKey = uploaded[0].GetProperty("fileKey").GetString();
        await using var scope = factory.Services.CreateAsyncScope();
        var current = (await scope.ServiceProvider.GetRequiredService<IGetAdminProductQuery>().QueryAsync(id))!;
        var command = scope.ServiceProvider.GetRequiredService<ISaveProductCommand>();
        var model = new SaveProductModel(current.Brand, current.NameAz, current.NameEn, null, null, null, null,
            true, false, false, false, 0, "imported-photo-fixture", current.CategoryIds, current.AudienceIds,
            [.. current.Variants.Select(variant =>
                new SaveVariantModel(variant.Id, variant.Volume, null, null, null, null, variant.Price, null, true, variant.IsDefault))]);
        using var first = new MemoryStream(Png(500, 500));
        await command.ExecuteAsync(id, model with
        {
            ImportedImages = new ImportedProductImages(["https://images.example.com/first.png"], [first])
        });
        var before = await PublicDetailAsync(client, id);
        var oldKey = before.GetProperty("images")[1].GetProperty("fileKey").GetString()!;

        using var replacement = new MemoryStream(Png(650, 500));
        await command.ExecuteAsync(id, model with
        {
            ImportedImages = new ImportedProductImages(["https://images.example.com/replacement.png"], [replacement])
        });

        var detail = await PublicDetailAsync(client, id);
        var keys = detail.GetProperty("images").EnumerateArray().Select(image => image.GetProperty("fileKey").GetString()).ToArray();
        Assert.Equal(2, keys.Length);
        Assert.Contains(manualKey, keys);
        Assert.DoesNotContain(oldKey, keys);
        Assert.Equal(6, FilesOnDisk(id).Length);
    }

    [Fact]
    public async Task Upload_two_images_creates_rows_and_files()
    {
        var productId = await NewProductAsync("Upload Two");
        using var client = await factory.CreateAdminClientAsync();

        var added = await UploadAsync(client, productId, ("a.png", Png(1000, 800)), ("b.png", Png(500, 500)));

        var images = added.EnumerateArray().ToList();
        Assert.Equal(2, images.Count);
        Assert.All(images, i => Assert.StartsWith($"products/{productId}/", i.GetProperty("fileKey").GetString()));
        Assert.Equal((1000, 800), (images[0].GetProperty("width").GetInt32(), images[0].GetProperty("height").GetInt32()));
        Assert.Equal((500, 500), (images[1].GetProperty("width").GetInt32(), images[1].GetProperty("height").GetInt32()));
        Assert.Equal(6, FilesOnDisk(productId).Length);
        var detail = await PublicDetailAsync(client, productId);
        Assert.Equal(
            images.Select(i => i.GetProperty("id").GetGuid()),
            detail.GetProperty("images").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()));

        await UploadAsync(client, productId, ("c.png", Png(100, 100)));
        Assert.Equal(3, await RowCountAsync(client, productId));
        Assert.Equal(9, FilesOnDisk(productId).Length);
    }

    [Fact]
    public async Task Upload_phone_photo_with_exif_orientation_6_is_stored_upright()
    {
        var productId = await NewProductAsync("Upload Rotated");
        using var client = await factory.CreateAdminClientAsync();
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "orientation-6.jpg"), Ct);

        var added = await UploadAsync(client, productId, ("phone.jpg", bytes));

        var image = Assert.Single(added.EnumerateArray());
        Assert.Equal((30, 60), (image.GetProperty("width").GetInt32(), image.GetProperty("height").GetInt32()));
    }

    [Fact]
    public async Task Upload_renamed_text_file_returns_400_and_writes_nothing()
    {
        var productId = await NewProductAsync("Upload Text");
        using var client = await factory.CreateAdminClientAsync();
        using var form = Form(("photo.jpg", "this is not an image"u8.ToArray()));

        var response = await client.PostAsync($"{ProductsUrl}/{productId}/images", form, Ct);

        await AssertFilesErrorAsync(response);
        Assert.Empty(FilesOnDisk(productId));
        Assert.Equal(0, await RowCountAsync(client, productId));
    }

    [Fact]
    public async Task Upload_with_a_bad_second_file_returns_400_and_removes_the_first()
    {
        var productId = await NewProductAsync("Upload Mixed");
        using var client = await factory.CreateAdminClientAsync();
        using var form = Form(("good.png", Png(300, 300)), ("bad.png", "nope"u8.ToArray()));

        var response = await client.PostAsync($"{ProductsUrl}/{productId}/images", form, Ct);

        await AssertFilesErrorAsync(response);
        Assert.Empty(FilesOnDisk(productId));
        Assert.Equal(0, await RowCountAsync(client, productId));
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("eleven-mb")]
    [InlineData("zero-files")]
    [InlineData("eleven-files")]
    public async Task Upload_rejected_by_request_validation_returns_400_with_files_key(string scenario)
    {
        var productId = await NewProductAsync($"Upload Invalid {scenario}");
        using var client = await factory.CreateAdminClientAsync();
        using var form = scenario switch
        {
            "empty" => Form(("empty.png", [])),
            "eleven-mb" => Form(("big.png", new byte[11 * 1024 * 1024])),
            "zero-files" => new MultipartFormDataContent { { new StringContent("x"), "other" } },
            _ => Form([.. Enumerable.Range(0, 11).Select(i => ($"{i}.png", Png(10, 10)))])
        };

        var response = await client.PostAsync($"{ProductsUrl}/{productId}/images", form, Ct);

        await AssertFilesErrorAsync(response);
        Assert.Empty(FilesOnDisk(productId));
        Assert.Equal(0, await RowCountAsync(client, productId));
    }

    [Fact]
    public async Task Upload_for_unknown_product_returns_404_and_writes_nothing()
    {
        using var client = await factory.CreateAdminClientAsync();
        var unknown = Guid.CreateVersion7();
        using var form = Form(("a.png", Png(100, 100)));

        var response = await client.PostAsync($"{ProductsUrl}/{unknown}/images", form, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(FilesOnDisk(unknown));
    }

    [Fact]
    public async Task Reorder_with_alts_then_public_detail_uses_new_order()
    {
        var productId = await NewProductAsync("Reorder Images");
        using var client = await factory.CreateAdminClientAsync();
        var added = await UploadAsync(client, productId, ("a.png", Png(100, 100)), ("b.png", Png(110, 110)), ("c.png", Png(120, 120)));
        var ids = added.EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToList();

        var response = await client.PutAsJsonAsync($"{ProductsUrl}/{productId}/images/order", new object[]
        {
            new { id = ids[2], altAz = "  Üz  ", altEn = "Front" },
            new { id = ids[0], altAz = (string?)null, altEn = "   " },
            new { id = ids[1], altAz = new string('x', 250), altEn = (string?)null }
        }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var images = (await PublicDetailAsync(client, productId)).GetProperty("images").EnumerateArray().ToList();
        Assert.Equal([ids[2], ids[0], ids[1]], images.Select(i => i.GetProperty("id").GetGuid()));
        Assert.Equal(("Üz", "Front"), (images[0].GetProperty("altAz").GetString(), images[0].GetProperty("altEn").GetString()));
        Assert.Equal(JsonValueKind.Null, images[1].GetProperty("altEn").ValueKind);
        Assert.Equal(new string('x', 200), images[2].GetProperty("altAz").GetString());
    }

    [Fact]
    public async Task Reorder_with_a_missing_image_returns_400_with_images_key()
    {
        var productId = await NewProductAsync("Reorder Invalid");
        using var client = await factory.CreateAdminClientAsync();
        var added = await UploadAsync(client, productId, ("a.png", Png(100, 100)), ("b.png", Png(100, 100)));
        var first = added[0].GetProperty("id").GetGuid();

        var response = await client.PutAsJsonAsync(
            $"{ProductsUrl}/{productId}/images/order", new object[] { new { id = first } }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors").TryGetProperty("images", out _));
    }

    [Fact]
    public async Task Reorder_for_unknown_product_returns_404()
    {
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync(
            $"{ProductsUrl}/{Guid.CreateVersion7()}/images/order", Array.Empty<object>(), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_image_removes_files()
    {
        var productId = await NewProductAsync("Delete Image");
        using var client = await factory.CreateAdminClientAsync();
        var added = await UploadAsync(client, productId, ("a.png", Png(100, 100)), ("b.png", Png(100, 100)));
        var firstId = added[0].GetProperty("id").GetGuid();
        var firstKey = added[0].GetProperty("fileKey").GetString()!;

        var response = await client.DeleteAsync($"{ProductsUrl}/{productId}/images/{firstId}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(3, FilesOnDisk(productId).Length);
        Assert.DoesNotContain(FilesOnDisk(productId), f => f.Replace('\\', '/').Contains(firstKey));
        Assert.Equal(1, await RowCountAsync(client, productId));
    }

    [Fact]
    public async Task Delete_image_of_another_product_or_unknown_image_returns_404_and_keeps_files()
    {
        var productId = await NewProductAsync("Delete Owner");
        var otherId = await NewProductAsync("Delete Other");
        using var client = await factory.CreateAdminClientAsync();
        var added = await UploadAsync(client, productId, ("a.png", Png(100, 100)));
        var imageId = added[0].GetProperty("id").GetGuid();

        var wrongProduct = await client.DeleteAsync($"{ProductsUrl}/{otherId}/images/{imageId}", Ct);
        var unknownImage = await client.DeleteAsync($"{ProductsUrl}/{productId}/images/{Guid.CreateVersion7()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, wrongProduct.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownImage.StatusCode);
        Assert.Equal(3, FilesOnDisk(productId).Length);
        Assert.Equal(1, await RowCountAsync(client, productId));
    }

    [Fact]
    public async Task Deleting_product_removes_uploaded_files()
    {
        var productId = await NewProductAsync("Delete Product Files");
        using var client = await factory.CreateAdminClientAsync();
        await UploadAsync(client, productId, ("a.png", Png(100, 100)), ("b.png", Png(100, 100)));
        Assert.Equal(6, FilesOnDisk(productId).Length);

        var response = await client.DeleteAsync($"{ProductsUrl}/{productId}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(FilesOnDisk(productId));
        Assert.False(Directory.Exists(Path.Combine(factory.ImagesPath, "products", productId.ToString())));
    }

    [Fact]
    public async Task Concurrent_uploads_allocate_distinct_positions()
    {
        using var client = await factory.CreateAdminClientAsync();
        var id = await NewProductAsync("Concurrent uploads");
        await Task.WhenAll(UploadAsync(client, id, ("a.png", Png(64, 64))), UploadAsync(client, id, ("b.png", Png(80, 80))));
        await using var connection = new Npgsql.NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new Npgsql.NpgsqlCommand(
            "SELECT count(DISTINCT sort_order) FROM product_images WHERE product_id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        Assert.Equal(2L, await command.ExecuteScalarAsync(Ct));
    }
}
