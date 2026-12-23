using System.Net;
using BestSecret.Api.Features.Import;

namespace BestSecret.Api.Tests.Import;

public sealed class ImportImageAddressPolicyTests
{
    private readonly ImportImageAddressPolicy _policy = new();

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.5.0.1")]
    [InlineData("100.64.0.1")]
    [InlineData("169.254.1.1")]
    [InlineData("172.16.1.1")]
    [InlineData("192.168.2.2")]
    [InlineData("::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("fc00::1")]
    [InlineData("fe80::1")]
    public void Blocks_non_public_address_ranges(string value) => Assert.False(_policy.IsPublic(IPAddress.Parse(value)));

    [Theory]
    [InlineData("file:///private/catalog.webp")]
    [InlineData("http://localhost/image.webp")]
    [InlineData("http://127.0.0.1/image.webp")]
    [InlineData("https://user@images.example.com/image.webp")]
    public void Rejects_unsupported_or_local_image_urls(string value) => Assert.Throws<InvalidDataException>(() => _policy.Parse(value));

    [Fact]
    public void Accepts_http_image_urls_and_public_addresses()
    {
        Assert.Equal("https://images.example.com/a.webp", _policy.Parse("https://images.example.com/a.webp").AbsoluteUri);
        Assert.True(_policy.IsPublic(IPAddress.Parse("8.8.8.8")));
        Assert.True(_policy.IsPublic(IPAddress.Parse("2606:4700::1111")));
    }
}
