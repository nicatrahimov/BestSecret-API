using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using SkiaSharp;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminAudiencesTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string Url = "api/v1/admin/audiences";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<JsonElement> AudienceAsync(HttpClient client, string url)
    {
        var rows = await client.GetFromJsonAsync<JsonElement>(url, Ct);

        return rows.EnumerateArray().Single(row => row.GetProperty("code").GetString() == "men");
    }

    [Fact]
    public async Task Update_audience_texts_shows_on_public_audiences()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var audience = await AudienceAsync(admin, Url);
        var id = audience.GetProperty("id").GetGuid();
        using var response = await admin.PutAsJsonAsync(
            $"{Url}/{id}", new { nameAz = "Yeni", nameEn = "New", taglineAz = " ", taglineEn = "New tagline" }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var storefront = factory.CreateClient();
        var updated = await AudienceAsync(storefront, "api/v1/audiences");

        Assert.Equal("Yeni", updated.GetProperty("nameAz").GetString());
        Assert.Equal("New", updated.GetProperty("nameEn").GetString());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("taglineAz").ValueKind);
        Assert.Equal("New tagline", updated.GetProperty("taglineEn").GetString());
    }

    [Fact]
    public async Task Audience_slug_cannot_change()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var original = await AudienceAsync(admin, Url);
        var id = original.GetProperty("id").GetGuid();
        using var response = await admin.PutAsJsonAsync(
            $"{Url}/{id}", new { nameAz = "Yeni", nameEn = "New", slugAz = "new-az", slugEn = "new-en", code = "women" }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await admin.GetFromJsonAsync<JsonElement>($"{Url}/{id}", Ct);
        foreach (var field in new[] { "slugAz", "slugEn", "code" })
        {
            Assert.Equal(original.GetProperty(field).GetString(), updated.GetProperty(field).GetString());
        }
    }

    [Fact]
    public async Task Upload_audience_image_sets_key()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var audience = await AudienceAsync(admin, Url);
        var id = audience.GetProperty("id").GetGuid();
        var key = await UploadAsync(admin, id);
        Assert.StartsWith($"audiences/{id}/", key);
        using var storefront = factory.CreateClient();
        var updated = await AudienceAsync(storefront, "api/v1/audiences");
        Assert.Equal(key, updated.GetProperty("imageKey").GetString());
        foreach (var width in new[] { 400, 800, 1600 })
        {
            Assert.True(File.Exists(Path.Combine(factory.ImagesPath, $"{key}-{width}.webp")));
        }
    }

    private async Task<string> UploadAsync(HttpClient admin, Guid id)
    {
        using var bitmap = new SKBitmap(20, 20);
        bitmap.Erase(SKColors.Green);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(png.ToArray()), "file", "audience.png");

        using var response = await admin.PostAsync($"{Url}/{id}/image", form, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return Assert.IsType<string>(body.GetProperty("imageKey").GetString());
    }

    [Fact]
    public async Task Concurrent_uploads_leave_only_the_current_image()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var audiences = await admin.GetFromJsonAsync<JsonElement>(Url, Ct);
        var id = audiences.EnumerateArray().Single(row => row.GetProperty("code").GetString() == "kids").GetProperty("id").GetGuid();

        var uploadedKeys = await Task.WhenAll(UploadAsync(admin, id), UploadAsync(admin, id));

        Assert.NotEqual(uploadedKeys[0], uploadedKeys[1]);
        var updated = await admin.GetFromJsonAsync<JsonElement>($"{Url}/{id}", Ct);
        var currentKey = Assert.IsType<string>(updated.GetProperty("imageKey").GetString());
        Assert.Contains(currentKey, uploadedKeys);
        var files = Directory.GetFiles(Path.Combine(factory.ImagesPath, "audiences", id.ToString()));
        var expected = new[] { 400, 800, 1600 }.Select(width => Path.GetFullPath($"{currentKey}-{width}.webp", factory.ImagesPath));
        Assert.Equal(expected.Order(), files.Order());
    }

    [Fact]
    public async Task Invalid_image_returns_400_with_file_key()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var audience = await AudienceAsync(admin, Url);
        var id = audience.GetProperty("id").GetGuid();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("bad image"u8.ToArray()), "file", "audience.jpg");

        using var response = await admin.PostAsync($"{Url}/{id}/image", form, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.True(problem.GetProperty("errors").TryGetProperty("file", out _));
    }

    [Fact]
    public async Task Unknown_audience_returns_404()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var url = $"{Url}/{Guid.CreateVersion7()}";
        using var get = await admin.GetAsync(url, Ct);
        using var put = await admin.PutAsJsonAsync(url, new { nameAz = "AZ", nameEn = "EN" }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
    }
}
