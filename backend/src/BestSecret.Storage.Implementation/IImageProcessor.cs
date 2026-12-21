using System.Collections.Immutable;

namespace BestSecret.Storage.Implementation;

internal interface IImageProcessor
{
    /// <exception cref="InvalidImageException">The content is not a decodable JPEG, PNG or WebP, or is too large.</exception>
    /// <summary>Output widths in ascending order.</summary>
    ImmutableList<int> TargetWidths { get; }

    ProcessedImage Process(Stream content);
}
