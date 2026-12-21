using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminSettingsTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string Url = "api/v1/admin/settings";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Update_settings_then_public_settings_returns_new_whatsapp_number()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var initial = await admin.GetFromJsonAsync<JsonElement>(Url, Ct);
        const string number = "994123456789";
        Assert.NotEqual(number, initial.GetProperty("whatsappNumber").GetString());
        using var response = await admin.PutAsJsonAsync(
            Url, new { whatsappNumber = number, phoneDisplay = " ", email = "shop@example.com", currencyCode = "USD" }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var storefront = factory.CreateClient();
        var updated = await storefront.GetFromJsonAsync<JsonElement>("api/v1/settings", Ct);

        Assert.Equal(number, updated.GetProperty("whatsappNumber").GetString());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("phoneDisplay").ValueKind);
        Assert.Equal("shop@example.com", updated.GetProperty("email").GetString());
        Assert.Equal("AZN", updated.GetProperty("currencyCode").GetString());
    }

    [Fact]
    public async Task Invalid_whatsapp_number_returns_400_with_key()
    {
        using var admin = await factory.CreateAdminClientAsync();
        using var response = await admin.PutAsJsonAsync(Url, new { whatsappNumber = "+994 70 340 84 34" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("Enter the number with country code, digits only, e.g. 994703408434.",
            problem.GetProperty("errors").GetProperty("whatsappNumber")[0].GetString());
    }
}
