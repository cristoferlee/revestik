using System.Xml.Linq;

namespace Revestik.Public;

public sealed record PublicSeoSitemapEntry(
    string SpanishPath,
    IReadOnlyList<string> AvailableLanguages,
    IReadOnlyList<string>? ImagePaths = null);

public static class PublicSeoSitemap
{
    private static readonly XNamespace SitemapNamespace =
        "http://www.sitemaps.org/schemas/sitemap/0.9";

    private static readonly XNamespace XhtmlNamespace =
        "http://www.w3.org/1999/xhtml";

    private static readonly XNamespace ImageNamespace =
        "http://www.google.com/schemas/sitemap-image/1.1";

    private const int MaximumImagesPerEntry = 5;

    public static string? Build(
        string? configuredOrigin,
        IEnumerable<PublicSeoSitemapEntry> entries)
    {
        var origin =
            PublicSeoUrls.ValidatedPublicOrigin(configuredOrigin);

        if (origin is null)
            return null;

        var urls = new SortedDictionary<string, XElement>(
            StringComparer.Ordinal);

        foreach (var group in entries.GroupBy(
            entry => entry.SpanishPath,
            StringComparer.Ordinal))
        {
            var path = group.Key;

            if (!IsEligiblePath(origin, path))
                continue;

            // Conflicting repeated entries cannot advertise languages
            // that are not consistently verified.
            var languages = group
                .Select(entry =>
                    PublicSeoLanguages.Normalize(
                        entry.AvailableLanguages))
                .Aggregate((left, right) =>
                    left.Intersect(right, StringComparer.Ordinal)
                        .ToArray());

            var links = PublicSeoUrls.ForVerifiedContent(
                origin + path,
                origin,
                languages);

            if (links is null)
                continue;

            // Conflicting entries may advertise only images
            // consistently associated with this public page.
            var images = group
                .Select(entry =>
                    (entry.ImagePaths ?? Array.Empty<string>())
                        .Where(imagePath =>
                            IsEligibleImagePath(path, imagePath))
                        .Distinct(StringComparer.Ordinal)
                        .ToArray())
                .Aggregate((left, right) =>
                    left.Intersect(right, StringComparer.Ordinal)
                        .ToArray())
                .Take(MaximumImagesPerEntry)
                .ToArray();

            foreach (var alternate in links.Alternates)
            {
                if (alternate.Language == "x-default")
                    continue;

                if (urls.ContainsKey(alternate.Url))
                    continue;

                var element = new XElement(
                    SitemapNamespace + "url",
                    new XElement(
                        SitemapNamespace + "loc",
                        alternate.Url),
                    links.Alternates.Select(link =>
                        new XElement(
                            XhtmlNamespace + "link",
                            new XAttribute("rel", "alternate"),
                            new XAttribute(
                                "hreflang", link.Language),
                            new XAttribute("href", link.Url))));

                element.Add(images.Select(imagePath =>
                    new XElement(
                        ImageNamespace + "image",
                        new XElement(
                            ImageNamespace + "loc",
                            origin + imagePath))));

                urls.Add(alternate.Url, element);
            }
        }

        var root = new XElement(
            SitemapNamespace + "urlset",
            new XAttribute(
                XNamespace.Xmlns + "xhtml",
                XhtmlNamespace.NamespaceName),
            new XAttribute(
                XNamespace.Xmlns + "image",
                ImageNamespace.NamespaceName),
            urls.Values);

        return new XDocument(root)
            .ToString(SaveOptions.DisableFormatting);
    }

    private static bool IsEligibleImagePath(
        string spanishPath, string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return false;

        var segments = spanishPath.Trim('/').Split('/');

        // Only resource detail pages advertise image associations.
        // Editorial pages and listing pages remain unchanged.
        var prefix = segments switch
        {
            ["es", "acabados", _] =>
                "/media/catalog/",

            ["es", "acabados", "categoria", _] =>
                "/media/catalog/",

            ["es", "proyectos", _] =>
                "/api/public/projects/images/",

            _ => null
        };

        if (prefix is null ||
            !imagePath.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        var idText = imagePath[prefix.Length..];

        if (!int.TryParse(
            idText,
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out var id) || id <= 0)
        {
            return false;
        }

        // Reject leading zeros, parameters, fragments and
        // noncanonical paths. Never accept external image URLs.
        return string.Equals(
            imagePath,
            prefix + id.ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            StringComparison.Ordinal);
    }

    private static bool IsEligiblePath(
        string origin, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        if (path != "/es" &&
            !path.StartsWith("/es/", StringComparison.Ordinal))
            return false;

        // Sitemap entries use stable canonical paths only.
        // Search, filters and session parameters are excluded.
        if (path.Contains('?') ||
            path.Contains('#') ||
            path.Contains('%') ||
            path.Contains('\\') ||
            path.Any(char.IsControl))
            return false;

        var candidate =
            PublicSeoUrls.Normalize(origin + path);

        return candidate is not null &&
            candidate.Path == path;
    }
}
