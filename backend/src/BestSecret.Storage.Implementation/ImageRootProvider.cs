using BestSecret.Configuration;
using Microsoft.Extensions.Hosting;

namespace BestSecret.Storage.Implementation;

internal sealed class ImageRootProvider(IBestSecretConfiguration configuration, IHostEnvironment environment)
    : IImageRootProvider
{
    public string Root
    {
        get
        {
            var imagesPath = configuration.Global.Storage.ImagesPath;
            return Path.IsPathRooted(imagesPath) ? imagesPath : Path.Combine(environment.ContentRootPath, imagesPath);
        }
    }
}
