using System.Collections.Immutable;
using BestSecret.Api.DevSeed.Entries;
using BestSecret.Api.Features.Import;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Models;
using BestSecret.Common.Text;
using BestSecret.Products.Commands;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Migrations;
using NSubstitute;

namespace BestSecret.Api.Tests.Import;

public sealed class CatalogImportCommandTests
{
    private readonly IImportFile _file = Substitute.For<IImportFile>();
    private readonly IImportCatalogQuery _catalog = Substitute.For<IImportCatalogQuery>();
    private readonly IDatabaseMigrator _migrator = Substitute.For<IDatabaseMigrator>();
    private readonly ICreateCategoryCommand _createCategory = Substitute.For<ICreateCategoryCommand>();
    private readonly IGetAdminProductQuery _admin = Substitute.For<IGetAdminProductQuery>();
    private readonly ISaveProductCommand _save = Substitute.For<ISaveProductCommand>();
    private readonly IImportImageDownloader _downloader = Substitute.For<IImportImageDownloader>();
    private readonly CatalogImportCommand _command;
    private readonly ImportCatalogState _state = new([], new Dictionary<string, Guid> { ["men"] = Guid.CreateVersion7() }, []);

    public CatalogImportCommandTests()
    {
        var slugs = Substitute.For<ISlugGenerator>();
        slugs.From(Arg.Any<string?>(), Arg.Any<string>()).Returns(call => call.ArgAt<string?>(0)?.Trim().ToLowerInvariant() ?? string.Empty);
        var categoryValidator = Substitute.For<ICreateCategoryValidator>();
        categoryValidator.Validate(Arg.Any<CreateCategoryModel>()).Returns(new Dictionary<string, string[]>());
        var productValidator = Substitute.For<ISaveProductValidator>();
        productValidator.Validate(Arg.Any<SaveProductModel>()).Returns(new Dictionary<string, string[]>());
        _catalog.QueryAsync().Returns(_state);
        _createCategory.ExecuteAsync(Arg.Any<CreateCategoryModel>()).Returns(_ => Guid.CreateVersion7());
        _command = new CatalogImportCommand(_file, _catalog, _migrator, slugs, categoryValidator, _createCategory, productValidator,
            _admin, _save, new ImportProductMapper(slugs), new ImportImageAddressPolicy(), _downloader);
    }

    [Fact]
    public async Task Dry_run_projects_parent_first_and_performs_no_writes_or_downloads()
    {
        Input([
            new CategoryEntry("child", "parent", "Alt", "Child"),
            new CategoryEntry("parent", null, "Əsas", "Parent")
        ], [Entry("new", ["https://cdn.example.com/p.webp"]) with { CategoryKeys = ["child"] }]);

        var report = await _command.ExecuteAsync("catalog.json", true, CancellationToken.None);

        Assert.Equal(1, report.Created);
        Assert.Equal(0, report.Inactive);
        Assert.Equal(0, report.Errors);
        var child = _state.Categories["child"];
        Assert.Equal(_state.Categories["parent"].Id, child.ParentId);
        _migrator.DidNotReceive().Migrate();
        await _createCategory.DidNotReceive().ExecuteAsync(Arg.Any<CreateCategoryModel>());
        await _save.DidNotReceive().ExecuteAsync(Arg.Any<Guid?>(), Arg.Any<SaveProductModel>());
        await _downloader.DidNotReceive().DownloadAsync(Arg.Any<Uri>(), Arg.Any<CancellationToken>());
        await _file.DidNotReceive().WriteReportAsync(Arg.Any<string>(), Arg.Any<ImportReport>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reimport_preserves_variant_identity_does_not_download_unchanged_urls_and_saves_a_priceless_draft()
    {
        var id = Guid.CreateVersion7();
        var variantId = Guid.CreateVersion7();
        const string unchangedUrl = "https://cdn.example.com/p.webp";
        _state.Products["same"] = new ImportedProductReference(id, "same", """["https://cdn.example.com/p.webp"]""");
        _admin.QueryAsync(id).Returns(new AdminProductModel(id, "Fixture", "Ətir", "Perfume", "etir", "perfume",
            null, null, true, true, false, false, 2, "same", [], [],
            [new ProductVariantModel(variantId, "50 ml", null, null, null, null, 25m, null, 0, true, true)], [], default));
        Input([new CategoryEntry("parent", null, "Əsas", "Parent")], [
            Entry("same", [unchangedUrl]),
            Entry("draft", []) with { Variants = [new VariantEntry(null, null, null, null, null, 0, null, false, false)] }
        ]);

        var report = await _command.ExecuteAsync("catalog.json", false, CancellationToken.None);

        Assert.Equal(1, report.Updated);
        Assert.Equal(1, report.Created);
        Assert.Equal(1, report.Inactive);
        await _save.Received(1).ExecuteAsync(id, Arg.Is<SaveProductModel>(model =>
            model.Variants.Count == 1 && model.Variants[0].Id == variantId && model.ImportedImages == null && model.IsFeatured && model.IsActive));
        await _save.Received(1).ExecuteAsync(null, Arg.Is<SaveProductModel>(model =>
            model.ExternalRef == "draft" && !model.IsActive && model.AllowIncompleteImport && model.Variants.Count == 0));
        await _downloader.DidNotReceive().DownloadAsync(Arg.Any<Uri>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_failed_image_download_skips_only_its_product_and_closes_previous_streams()
    {
        var first = new MemoryStream([1, 2, 3]);
        _downloader.DownloadAsync(new Uri("https://cdn.example.com/one.webp"), Arg.Any<CancellationToken>()).Returns(first);
        _downloader.DownloadAsync(new Uri("https://cdn.example.com/missing.webp"), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<Stream>(new HttpRequestException("Unavailable")));
        Input([new CategoryEntry("parent", null, "Əsas", "Parent")],
            [Entry("failed", ["https://cdn.example.com/one.webp", "https://cdn.example.com/missing.webp"]), Entry("next", [])]);

        var report = await _command.ExecuteAsync("catalog.json", false, CancellationToken.None);

        Assert.Equal(1, report.Errors);
        Assert.Equal(1, report.Created);
        Assert.False(first.CanRead);
        await _save.Received(1).ExecuteAsync(null, Arg.Is<SaveProductModel>(model => model.ExternalRef == "next"));
        await _save.DidNotReceive().ExecuteAsync(Arg.Any<Guid?>(), Arg.Is<SaveProductModel>(model => model.ExternalRef == "failed"));
    }

    private ProductEntry Entry(string key, ImmutableList<string> urls) =>
        new(key, "Fixture", "Ətir", "Perfume", null, null, null, false, false, false,
            ["parent"], ["men"], urls, [new VariantEntry("50 ml", null, null, null, null, 30m, null, true, true)]);

    private void Input(ImmutableList<CategoryEntry> categories, ImmutableList<ProductEntry> products) =>
        _file.ReadAsync("catalog.json", CancellationToken.None).Returns(new ImportInput(new CatalogFile(categories, products), []));
}
