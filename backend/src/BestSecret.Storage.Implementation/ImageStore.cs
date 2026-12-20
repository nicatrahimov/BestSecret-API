namespace BestSecret.Storage.Implementation;

internal sealed class ImageStore(IImageProcessor processor, IImageRootProvider rootProvider) : IImageStore
{
    public async Task<StoredImageModel> SaveAsync(Stream content, string folder)
    {
        var directory = ResolvePath(folder);
        var processed = processor.Process(content);

        var imageId = Guid.CreateVersion7().ToString();
        var key = $"{folder}/{imageId}";
        Directory.CreateDirectory(directory);

        var written = new List<string>();
        try
        {
            foreach (var size in processed.Sizes)
            {
                var path = Path.Combine(directory, $"{imageId}-{size.TargetWidth}.webp");
                written.Add(path);
                await File.WriteAllBytesAsync(path, size.WebpBytes);
            }
        }
        catch
        {
            await Task.Run(() => DeleteFiles(written));
            throw;
        }

        var largest = Math.Min(processor.TargetWidths[^1], processed.Width);
        var height = Math.Max(1, (int)Math.Round((double)processed.Height * largest / processed.Width));
        return new StoredImageModel(key, largest, height);
    }

    public Task DeleteAsync(string key)
    {
        var path = ResolvePath(key);
        return Task.Run(() => DeleteFiles(processor.TargetWidths.Select(w => $"{path}-{w}.webp")));
    }

    public Task DeleteFolderAsync(string folder)
    {
        var path = ResolvePath(folder);
        return Task.Run(() =>
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        });
    }

    private string ResolvePath(string relative)
    {
        var segments = relative.Split('/');
        if (segments.Any(s => s.Length == 0 || s is "." or ".." || s.Contains('\\') || s.Contains(':')))
        {
            throw new ArgumentException($"Invalid storage path '{relative}'.", nameof(relative));
        }

        return Path.Combine([rootProvider.Root, .. segments]);
    }

    private void DeleteFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
