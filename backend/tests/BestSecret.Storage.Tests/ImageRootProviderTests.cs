using BestSecret.Configuration;
using BestSecret.Configuration.Global;
using BestSecret.Storage.Implementation;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace BestSecret.Storage.Tests;

public sealed class ImageRootProviderTests
{
    [Fact]
    public void Absolute_path_is_used_as_is()
    {
        var absolute = Path.Combine(Path.GetTempPath(), "images");

        Assert.Equal(absolute, Create(absolute, "/content").Root);
    }

    [Fact]
    public void Relative_path_is_resolved_against_content_root()
    {
        var contentRoot = Path.Combine(Path.GetTempPath(), "content");

        Assert.Equal(Path.Combine(contentRoot, "data/images"), Create("data/images", contentRoot).Root);
    }

    private ImageRootProvider Create(string imagesPath, string contentRoot)
    {
        var configuration = Substitute.For<IBestSecretConfiguration>();
        configuration.Global.Returns(CreateGlobal(imagesPath));
        var environment = Substitute.For<IHostEnvironment>();
        environment.ContentRootPath.Returns(contentRoot);
        return new ImageRootProvider(configuration, environment);
    }

    private GlobalConfiguration CreateGlobal(string imagesPath) => new(
        new DatabaseConfiguration(""), new SiteConfiguration(new Uri("https://example.test")), new ApiConfiguration(false),
        new JwtConfiguration(""), new AdminConfiguration(null, null, 5), new StorageConfiguration(imagesPath));
}
