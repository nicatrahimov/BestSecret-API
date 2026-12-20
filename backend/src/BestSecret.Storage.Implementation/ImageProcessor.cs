using System.Collections.Immutable;
using SkiaSharp;

namespace BestSecret.Storage.Implementation;

internal sealed class ImageProcessor : IImageProcessor
{
    private const long MaxPixels = 40_000_000;
    private const int WebpQuality = 80;
    public ImmutableList<int> TargetWidths { get; } = [400, 800, 1600];

    public ProcessedImage Process(Stream content)
    {
        using var data = SKData.Create(content);
        using var codec = data.Size == 0 ? null : SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
        {
            throw new InvalidImageException("File is not a JPEG, PNG or WebP image.");
        }

        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            throw new InvalidImageException("Image is too large.");
        }

        using var decoded = SKBitmap.Decode(codec) ?? throw new InvalidImageException("File is not a JPEG, PNG or WebP image.");
        using var upright = ApplyOrigin(decoded, codec.EncodedOrigin);

        var sizes = TargetWidths
            .Select(target => new ProcessedSize(target, Encode(upright, Math.Min(target, upright.Width))))
            .ToImmutableList();

        return new ProcessedImage(upright.Width, upright.Height, sizes);
    }

    private byte[] Encode(SKBitmap source, int width)
    {
        var height = Math.Max(1, (int)Math.Round((double)source.Height * width / source.Width));
        using var resized = width == source.Width
            ? source.Copy()
            : source.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
              ?? throw new InvalidImageException("Image could not be resized.");
        using var image = SKImage.FromBitmap(resized);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, WebpQuality)
            ?? throw new InvalidImageException("Image could not be encoded.");
        return encoded.ToArray();
    }

    private SKBitmap ApplyOrigin(SKBitmap source, SKEncodedOrigin origin)
    {
        var w = (float)source.Width;
        var h = (float)source.Height;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity,
        };

        if (matrix.IsIdentity)
        {
            return source.Copy();
        }

        var result = new SKBitmap(new SKImageInfo(swap ? source.Height : source.Width, swap ? source.Width : source.Height, source.ColorType, source.AlphaType));
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(matrix);
        canvas.DrawBitmap(source, 0, 0);
        return result;
    }
}
