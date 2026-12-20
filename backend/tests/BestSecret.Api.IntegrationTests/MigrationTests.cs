using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Npgsql;

namespace BestSecret.Api.IntegrationTests;

public sealed class MigrationTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<NpgsqlConnection> OpenMigratedConnectionAsync()
    {
        // Creating the client starts the host, which runs the migrations.
        using var client = factory.CreateClient();
        var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    [Fact]
    public async Task Migrations_create_all_tables()
    {
        await using var connection = await OpenMigratedConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE' ORDER BY table_name",
            connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        var tables = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            tables.Add(reader.GetString(0));
        }

        Assert.Equal(
        [
            "admin_users", "audiences", "banners", "categories", "product_audiences", "product_categories",
            "product_images", "product_variants", "products", "schemaversions", "store_settings"
        ], tables);
    }

    [Fact]
    public async Task Reference_data_is_seeded()
    {
        await using var connection = await OpenMigratedConnectionAsync();

        await using (var audiences = new NpgsqlCommand("SELECT code, sort_order FROM audiences ORDER BY sort_order", connection))
        await using (var reader = await audiences.ExecuteReaderAsync(TestContext.Current.CancellationToken))
        {
            var rows = new List<(string, int)>();
            while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                rows.Add((reader.GetString(0), reader.GetInt32(1)));
            }

            Assert.Equal([("men", 1), ("women", 2), ("kids", 3)], rows);
        }

        await using var settings = new NpgsqlCommand("SELECT id, whatsapp_number, currency_code FROM store_settings", connection);
        await using var settingsReader = await settings.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        Assert.True(await settingsReader.ReadAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, settingsReader.GetInt16(0));
        Assert.Equal("994703408434", settingsReader.GetString(1));
        Assert.Equal("AZN", settingsReader.GetString(2));
        Assert.False(await settingsReader.ReadAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Sale_price_not_below_price_is_rejected_by_database()
    {
        await using var connection = await OpenMigratedConnectionAsync();
        var productId = Guid.CreateVersion7();

        await using (var product = new NpgsqlCommand(
            "INSERT INTO products (id, brand, slug_az, slug_en) VALUES (@id, 'Brand', 'sale-az', 'sale-en')", connection))
        {
            product.Parameters.AddWithValue("id", productId);
            await product.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        await using var variant = new NpgsqlCommand(
            "INSERT INTO product_variants (id, product_id, price, sale_price) VALUES (@id, @productId, 100, 100)", connection);
        variant.Parameters.AddWithValue("id", Guid.CreateVersion7());
        variant.Parameters.AddWithValue("productId", productId);

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => variant.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
        Assert.Equal("23514", exception.SqlState);
    }

    [Fact]
    public async Task Health_reports_database_ok()
    {
        var response = await factory.CreateClient().GetAsync("/api/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("ok", body.GetProperty("status").GetString());
        Assert.Equal("ok", body.GetProperty("database").GetString());
    }
}
