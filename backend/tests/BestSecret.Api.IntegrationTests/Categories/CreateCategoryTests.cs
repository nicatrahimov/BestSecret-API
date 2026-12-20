using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Models;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Categories;

public sealed class CreateCategoryTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<Guid> CreateAsync(string nameAz, string nameEn, Guid? parentId = null)
    {
        _ = factory.Services;
        using var scope = factory.Services.CreateScope();
        var command = scope.ServiceProvider.GetRequiredService<ICreateCategoryCommand>();

        return await command.ExecuteAsync(new CreateCategoryModel(parentId, nameAz, nameEn, 0, true));
    }

    private async Task<(string SlugAz, string SlugEn)> SlugsAsync(Guid id)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT slug_az, slug_en FROM categories WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));

        return (reader.GetString(0), reader.GetString(1));
    }

    [Fact]
    public async Task Creates_category_with_transliterated_slugs()
    {
        var id = await CreateAsync("Kişi ətirləri", "Men's perfume");

        var slugs = await SlugsAsync(id);
        Assert.Equal("kisi-etirleri", slugs.SlugAz);
        Assert.Equal("mens-perfume", slugs.SlugEn);
    }

    [Fact]
    public async Task Duplicate_name_gets_numbered_slug()
    {
        var catalog = new TestCatalog(factory);
        await catalog.CategoryAsync("Perfumes");

        var second = await catalog.CategoryAsync("Perfumes");

        Assert.Equal("perfumes-2", (await SlugsAsync(second)).SlugEn);
    }

    [Fact]
    public async Task Slug_is_unique_across_languages()
    {
        var first = await CreateAsync("Azadlıq", "Libre");
        var second = await CreateAsync("Libre", "Libre Intense");

        Assert.Equal("libre", (await SlugsAsync(first)).SlugEn);
        Assert.Equal("libre-2", (await SlugsAsync(second)).SlugAz);
    }

    [Fact]
    public async Task Third_level_is_rejected()
    {
        var catalog = new TestCatalog(factory);
        var root = await catalog.CategoryAsync("Root");
        var child = await catalog.CategoryAsync("Child", root);

        var exception = await Assert.ThrowsAsync<CategoryValidationException>(
            () => catalog.CategoryAsync("Grandchild", child));

        Assert.Contains("parentId", exception.Errors.Keys);
    }

    [Fact]
    public async Task Unknown_parent_is_rejected()
    {
        var exception = await Assert.ThrowsAsync<CategoryValidationException>(
            () => CreateAsync("Alt", "Sub", Guid.CreateVersion7()));

        Assert.Contains("parentId", exception.Errors.Keys);
    }

    [Fact]
    public async Task Blank_name_is_rejected()
    {
        var exception = await Assert.ThrowsAsync<CategoryValidationException>(() => CreateAsync("  ", "Name"));

        Assert.Contains("nameAz", exception.Errors.Keys);
    }
}
