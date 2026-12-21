using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using SkiaSharp;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminBannersTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string Url = "api/v1/admin/banners";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> CreateAsync(HttpClient admin)
    {
        using var response = await admin.PostAsJsonAsync(Url, new { titleAz = "Sample", isActive = true }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var id = body.GetProperty("id").GetGuid();
        var location = response.Headers.Location!;
        Assert.StartsWith("/api/v1/admin/banners/", location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString);
        using var detail = await admin.GetAsync(response.Headers.Location, Ct);
        detail.EnsureSuccessStatusCode();
        Assert.Equal(id, (await detail.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid());
        return id;
    }

    private async Task<bool> IsPublicAsync(Guid id)
    {
        using var storefront = factory.CreateClient();
        var rows = await storefront.GetFromJsonAsync<JsonElement>("api/v1/banners", Ct);
        return rows.EnumerateArray().Any(row => row.GetProperty("id").GetGuid() == id);
    }

    private async Task<string> UploadAsync(HttpClient admin, Guid id)
    {
        using var bitmap = new SKBitmap(20, 20);
        bitmap.Erase(SKColors.Green);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(png.ToArray()), "file", "banner.png");

        using var response = await admin.PostAsync($"{Url}/{id}/image", form, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return Assert.IsType<string>(body.GetProperty("imageKey").GetString());
    }

    [Fact]
    public async Task Banner_without_image_is_hidden_publicly_until_image_uploaded()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(admin);
        Assert.False(await IsPublicAsync(id));
        await UploadAsync(admin, id);
        Assert.True(await IsPublicAsync(id));
    }

    [Fact]
    public async Task Inactive_banner_is_hidden_publicly()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(admin);
        await UploadAsync(admin, id);
        using var response = await admin.PutAsJsonAsync($"{Url}/{id}", new { isActive = false }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await IsPublicAsync(id));
        var rows = await admin.GetFromJsonAsync<JsonElement>(Url, Ct);
        Assert.Contains(rows.EnumerateArray(), row => row.GetProperty("id").GetGuid() == id && !row.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Delete_banner_removes_files()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(admin);
        var key = await UploadAsync(admin, id);
        Assert.True(File.Exists(Path.Combine(factory.ImagesPath, $"{key}-400.webp")));
        using var deleted = await admin.DeleteAsync($"{Url}/{id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(Directory.Exists(Path.Combine(factory.ImagesPath, "banners", id.ToString())));
        using var missing = await admin.GetAsync($"{Url}/{id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Protocol_relative_link_returns_400()
    {
        using var admin = await factory.CreateAdminClientAsync();
        using var response = await admin.PostAsJsonAsync(Url, new { linkUrl = "//other.example" }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.True(problem.GetProperty("errors").TryGetProperty("linkUrl", out _));
    }
}
