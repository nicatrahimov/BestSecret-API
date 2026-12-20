using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace BestSecret.Api.Features.Seo;

/// <summary>Builds sitemap XML; each page yields an AZ and an EN entry with hreflang alternates.</summary>
internal sealed class SitemapBuilder : ISitemapBuilder
{
    private readonly XNamespace _sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private readonly XNamespace _xhtml = "http://www.w3.org/1999/xhtml";

    public string Build(Uri baseUrl, IEnumerable<(string Az, string En, DateTime? LastMod)> pages)
    {
        var root = new XElement(_sitemap + "urlset", new XAttribute(XNamespace.Xmlns + "xhtml", _xhtml.NamespaceName));

        foreach (var (az, en, lastMod) in pages)
        {
            var azUrl = Absolute(baseUrl, az);
            var enUrl = Absolute(baseUrl, en);
            root.Add(Entry(azUrl, azUrl, enUrl, lastMod));
            root.Add(Entry(enUrl, azUrl, enUrl, lastMod));
        }

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        var builder = new StringBuilder();
        using (var writer = new Utf8StringWriter(builder))
        {
            document.Save(writer);
        }

        return builder.ToString();
    }

    private XElement Entry(string loc, string azUrl, string enUrl, DateTime? lastMod)
    {
        var entry = new XElement(_sitemap + "url", new XElement(_sitemap + "loc", loc));
        if (lastMod is { } date)
        {
            entry.Add(new XElement(_sitemap + "lastmod", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }

        entry.Add(Alternate("az", azUrl), Alternate("en", enUrl), Alternate("x-default", azUrl));

        return entry;
    }

    private XElement Alternate(string language, string href) =>
        new(_xhtml + "link", new XAttribute("rel", "alternate"), new XAttribute("hreflang", language), new XAttribute("href", href));

    private string Absolute(Uri baseUrl, string path) =>
        baseUrl.AbsoluteUri.TrimEnd('/') + (path.StartsWith('/') ? path : "/" + path);
}
