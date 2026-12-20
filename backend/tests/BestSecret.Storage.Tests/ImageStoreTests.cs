using BestSecret.Storage.Implementation;
using NSubstitute;
using SkiaSharp;

namespace BestSecret.Storage.Tests;

public sealed class ImageStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "bs-images-" + Guid.NewGuid().ToString("N"));
    private readonly ImageStore _store;
    private readonly TestImages _images = new();

    public ImageStoreTests()
    {
        var rootProvider = Substitute.For<IImageRootProvider>();
        rootProvider.Root.Returns(_root);
        _store = new ImageStore(new ImageProcessor(), rootProvider);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task Save_writes_three_files_and_returns_key()
    {
        using var stream = new MemoryStream(_images.Create(2000, 1000, SKEncodedImageFormat.Png));

        var result = await _store.SaveAsync(stream, "products/abc");

        Assert.StartsWith("products/abc/", result.Key);
        Assert.True(Guid.TryParse(result.Key["products/abc/".Length..], out _));
        Assert.Equal(1600, result.Width);
        Assert.Equal(800, result.Height);
        foreach (var width in new[] { 400, 800, 1600 })
        {
            Assert.True(File.Exists(Path.Combine(_root, "products", "abc", $"{result.Key.Split('/')[2]}-{width}.webp")));
        }
    }

    [Fact]
    public async Task Delete_removes_all_sizes_and_ignores_missing()
    {
        using var stream = new MemoryStream(_images.Create(900, 900, SKEncodedImageFormat.Jpeg));
        var saved = await _store.SaveAsync(stream, "banners/b1");

        await _store.DeleteAsync(saved.Key);
        await _store.DeleteAsync(saved.Key);
        await _store.DeleteAsync("banners/b1/missing");

        Assert.Empty(Directory.GetFiles(Path.Combine(_root, "banners", "b1")));
    }

    [Fact]
    public async Task Delete_folder_removes_everything()
    {
        using var first = new MemoryStream(_images.Create(900, 900, SKEncodedImageFormat.Jpeg));
        using var second = new MemoryStream(_images.Create(900, 900, SKEncodedImageFormat.Jpeg));
        await _store.SaveAsync(first, "products/p1");
        await _store.SaveAsync(second, "products/p1");

        await _store.DeleteFolderAsync("products/p1");
        await _store.DeleteFolderAsync("products/p1");

        Assert.False(Directory.Exists(Path.Combine(_root, "products", "p1")));
    }

    [Fact]
    public async Task Invalid_image_writes_nothing()
    {
        using var stream = new MemoryStream("hello"u8.ToArray());

        await Assert.ThrowsAsync<InvalidImageException>(() => _store.SaveAsync(stream, "products/p2"));

        Assert.False(Directory.Exists(Path.Combine(_root, "products", "p2")));
    }

    [Theory]
    [InlineData("../evil")]
    [InlineData("products/../../evil")]
    [InlineData("/rooted")]
    [InlineData("C:/rooted")]
    [InlineData("")]
    public async Task Hostile_folder_or_key_is_rejected(string value)
    {
        using var stream = new MemoryStream(_images.Create(10, 10, SKEncodedImageFormat.Png));

        await Assert.ThrowsAsync<ArgumentException>(() => _store.SaveAsync(stream, value));
        await Assert.ThrowsAsync<ArgumentException>(() => _store.DeleteAsync(value));
        await Assert.ThrowsAsync<ArgumentException>(() => _store.DeleteFolderAsync(value));
    }
}
