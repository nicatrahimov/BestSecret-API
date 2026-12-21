namespace BestSecret.Storage;

/// <summary>Width and height are those of the largest stored file.</summary>
public sealed record StoredImageModel(string Key, int Width, int Height);
