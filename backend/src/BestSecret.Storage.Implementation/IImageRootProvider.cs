namespace BestSecret.Storage.Implementation;

internal interface IImageRootProvider
{
    /// <summary>Absolute path of the images root folder.</summary>
    string Root { get; }
}
