namespace BestSecret.Api.Features.Seo;

public interface ISitemapBuilder
{
    /// <param name="baseUrl">Site base URL.</param>
    /// <param name="pages">Paths: Az and En are root-relative (e.g. "/mehsul/x"), "/" being the home page.</param>
    string Build(Uri baseUrl, IEnumerable<(string Az, string En, DateTime? LastMod)> pages);
}
