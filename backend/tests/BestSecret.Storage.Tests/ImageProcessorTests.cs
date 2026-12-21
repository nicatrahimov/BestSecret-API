using System.Text;
using BestSecret.Storage.Implementation;
using SkiaSharp;

namespace BestSecret.Storage.Tests;

public sealed class ImageProcessorTests
{
    private readonly ImageProcessor _processor = new();
    private readonly TestImages _images = new();

    [Theory]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public void Png_jpeg_and_webp_are_accepted(SKEncodedImageFormat format)
    {
        using var stream = new MemoryStream(_images.Create(2000, 1000, format));

        var result = _processor.Process(stream);

        Assert.Equal(2000, result.Width);
        Assert.Equal(1000, result.Height);
        Assert.Equal([400, 800, 1600], result.Sizes.Select(s => s.TargetWidth));
        Assert.Equal([400, 800, 1600], result.Sizes.Select(s => Decode(s.WebpBytes).Width));
        Assert.Equal([200, 400, 800], result.Sizes.Select(s => Decode(s.WebpBytes).Height));
    }

    [Fact]
    public void Small_original_is_not_upscaled()
    {
        using var stream = new MemoryStream(_images.Create(300, 150, SKEncodedImageFormat.Png));

        var result = _processor.Process(stream);

        Assert.Equal(3, result.Sizes.Count);
        Assert.All(result.Sizes, s => Assert.Equal(300, Decode(s.WebpBytes).Width));
        Assert.All(result.Sizes, s => Assert.Equal(150, Decode(s.WebpBytes).Height));
    }

    [Fact]
    public void Text_bytes_are_rejected()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("hello"));

        var ex = Assert.Throws<InvalidImageException>(() => _processor.Process(stream));

        Assert.Equal("File is not a JPEG, PNG or WebP image.", ex.Message);
        Assert.Contains("files", ex.Errors.Keys);
    }

    [Fact]
    public void Empty_stream_is_rejected()
    {
        using var stream = new MemoryStream();

        Assert.Throws<InvalidImageException>(() => _processor.Process(stream));
    }

    [Fact]
    public void Unsupported_format_is_rejected()
    {
        // 1x1 GIF: SkiaSharp decodes GIF but cannot encode it.
        using var stream = new MemoryStream(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7"));

        var ex = Assert.Throws<InvalidImageException>(() => _processor.Process(stream));

        Assert.Equal("File is not a JPEG, PNG or WebP image.", ex.Message);
    }

    [Fact]
    public void Image_over_40_megapixels_is_rejected()
    {
        using var stream = new MemoryStream(_images.Create(7000, 6000, SKEncodedImageFormat.Png));

        var ex = Assert.Throws<InvalidImageException>(() => _processor.Process(stream));

        Assert.Equal("Image is too large.", ex.Message);
    }

    [Fact]
    public void Orientation_6_is_applied()
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "orientation-6.jpg"));
        using (var codec = SKCodec.Create(new MemoryStream(bytes)))
        {
            Assert.Equal(SKEncodedOrigin.RightTop, codec.EncodedOrigin);
            Assert.Equal(60, codec.Info.Width);
            Assert.Equal(30, codec.Info.Height);
        }

        using var stream = new MemoryStream(bytes);
        var result = _processor.Process(stream);

        Assert.Equal(30, result.Width);
        Assert.Equal(60, result.Height);
        Assert.All(result.Sizes, s => Assert.Equal(30, Decode(s.WebpBytes).Width));
        Assert.All(result.Sizes, s => Assert.Equal(60, Decode(s.WebpBytes).Height));
    }

    [Fact]
    public void Output_is_webp()
    {
        using var stream = new MemoryStream(_images.Create(500, 500, SKEncodedImageFormat.Jpeg));

        var result = _processor.Process(stream);

        Assert.All(result.Sizes, s =>
        {
            Assert.Equal("RIFF", Encoding.ASCII.GetString(s.WebpBytes, 0, 4));
            Assert.Equal("WEBP", Encoding.ASCII.GetString(s.WebpBytes, 8, 4));
        });
    }

    private SKImageInfo Decode(byte[] bytes)
    {
        using var codec = SKCodec.Create(new MemoryStream(bytes));
        return codec.Info;
    }
}
