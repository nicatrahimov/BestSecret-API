namespace BestSecret.Storage;

public interface IImageStore
{
    /// <summary>Stores three WebP sizes under <c>{folder}/{imageId}</c> and returns that key.</summary>
    Task<StoredImageModel> SaveAsync(Stream content, string folder);

    /// <summary>Deletes all sizes of the image; missing files are ignored.</summary>
    Task DeleteAsync(string key);

    /// <summary>Deletes the folder recursively; a missing folder is ignored.</summary>
    Task DeleteFolderAsync(string folder);
}
