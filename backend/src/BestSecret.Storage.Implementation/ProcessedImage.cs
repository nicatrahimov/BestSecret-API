using System.Collections.Immutable;

namespace BestSecret.Storage.Implementation;

/// <summary>Width and height are those of the upright original, before resizing.</summary>
internal sealed record ProcessedImage(int Width, int Height, ImmutableList<ProcessedSize> Sizes);
