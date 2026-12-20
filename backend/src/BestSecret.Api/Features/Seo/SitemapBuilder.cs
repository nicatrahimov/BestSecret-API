using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace BestSecret.Api.Features.Seo;

/// <summary>Builds sitemap XML; each page yields an AZ and an EN entry with hreflang alternates.</summary>
public static class SitemapBuilder
{
    private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";

    /// <param name="baseUrl">Site base URL.</param>
    /// <param name="pages">Paths: Az and En are root-relative (e.g. "/mehsul/x"), "/" being the home page.</param>
    public static string Build(Uri baseUrl, IEnumerable<(string Az, string En, DateTime? LastMod)> pages)
    {
        var root = new XElement(Sitemap + "urlset", new XAttribute(XNamespace.Xmlns + "xhtml", Xhtml.NamespaceName));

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

    private static XElement Entry(string loc, string azUrl, string enUrl, DateTime? lastMod)
    {
        var entry = new XElement(Sitemap + "url", new XElement(Sitemap + "loc", loc));
        if (lastMod is { } date)
        {
            entry.Add(new XElement(Sitemap + "lastmod", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }

        entry.Add(Alternate("az", azUrl), Alternate("en", enUrl), Alternate("x-default", azUrl));

        return entry;
    }

    private static XElement Alternate(string language, string href) =>
        new(Xhtml + "link", new XAttribute("rel", "alternate"), new XAttribute("hreflang", language), new XAttribute("href", href));

    private static string Absolute(Uri baseUrl, string path) =>
        baseUrl.AbsoluteUri.TrimEnd('/') + (path.StartsWith('/') ? path : "/" + path);

    private sealed class Utf8StringWriter(StringBuilder builder) : StringWriter(builder, CultureInfo.InvariantCulture)
    {
        public override Encoding Encoding => Encoding.UTF8;
    }
}
