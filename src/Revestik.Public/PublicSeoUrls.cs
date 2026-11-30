using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;

namespace Revestik.Public;

/// <summary>
/// A normalized SEO URL candidate, not proof of published content.
/// Dynamic routes require additional content validation before advertising.
/// </summary>
public sealed record PublicSeoUrlCandidate(
    string Path,
    bool RequiresContentVerification);

public static class PublicSeoUrls
{
    public static string? ValidatedPublicOrigin(string? configured)
    {
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            uri.IsLoopback ||
            uri.HostNameType != UriHostNameType.Dns ||
            !uri.IsDefaultPort ||
            !string.IsNullOrEmpty(uri.UserInfo))
            return null;

        return SiteLinks.ValidatedPublicBaseUrl(configured);
    }

    public static PublicSeoUrlCandidate? Normalize(string? currentUri)
    {
        if (!Uri.TryCreate(currentUri, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https"))
            return null;

        var rawPath = uri.AbsolutePath;

        if (rawPath.Contains("//", StringComparison.Ordinal) ||
            rawPath.Contains('%'))
            return null;

        var path = rawPath.TrimEnd('/');

        if (path.Length == 0 ||
            !SiteLinks.IsKnownPublicRoute(uri.AbsoluteUri))
            return null;

        var parts = path.TrimStart('/').Split('/');
        var section = SiteLinks.PageFromUri(uri.AbsoluteUri);

        var isCategory = parts.Length == 4 && section == 2;

        if (isCategory)
        {
            var expectedSegment = parts[0] switch
            {
                "en" => "category",
                "de" => "kategorie",
                _ => "categoria"
            };

            if (parts[2] != expectedSegment ||
                !SiteLinks.IsProjectSlug(parts[3]))
                return null;
        }
        else if (parts.Length == 3)
        {
            if (!SiteLinks.IsProjectSlug(parts[2]))
                return null;
        }

        var supportsPagination =
            (parts.Length == 2 && section is 1 or 2) ||
            isCategory;

        var pageNumber = 1;
        var query = QueryHelpers.ParseQuery(uri.Query);

        foreach (var parameter in query)
        {
            if (IsIgnoredParameter(parameter.Key))
                continue;

            if (parameter.Key != "page" ||
                !supportsPagination ||
                parameter.Value.Count != 1 ||
                !int.TryParse(
                    parameter.Value.ToString(),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out pageNumber) ||
                pageNumber < 1)
                return null;
        }

        if (pageNumber > 1)
        {
            path += "?page=" +
                pageNumber.ToString(CultureInfo.InvariantCulture);
        }

        return new PublicSeoUrlCandidate(
            path,
            RequiresContentVerification:
                parts.Length > 2 || pageNumber > 1);
    }

    public static string? EditorialCanonical(
        string? currentUri,
        string? configuredOrigin)
    {
        var origin = ValidatedPublicOrigin(configuredOrigin);
        var candidate = Normalize(currentUri);

        if (origin is null ||
            candidate is null ||
            candidate.RequiresContentVerification)
            return null;

        return origin + candidate.Path;
    }

    /// <summary>
    /// The caller must already have verified published content
    /// and the existence of the requested page.
    /// This method performs no HTTP or database calls.
    /// </summary>
    public static PublicSeoLinkSet? ForVerifiedContent(
        string? currentUri,
        string? configuredOrigin,
        IEnumerable<string>? availableLanguages) =>
        BuildLinkSet(currentUri, configuredOrigin, availableLanguages,
            requireEditorialCandidate: false);

    public static PublicSeoLinkSet? ForEditorialContent(
        string? currentUri,
        string? configuredOrigin,
        IEnumerable<string>? availableLanguages) =>
        BuildLinkSet(currentUri, configuredOrigin, availableLanguages,
            requireEditorialCandidate: true);

    private static PublicSeoLinkSet? BuildLinkSet(
        string? currentUri,
        string? configuredOrigin,
        IEnumerable<string>? availableLanguages,
        bool requireEditorialCandidate)
    {
        var origin = ValidatedPublicOrigin(configuredOrigin);
        var candidate = Normalize(currentUri);

        if (origin is null || candidate is null ||
            (requireEditorialCandidate && candidate.RequiresContentVerification))
            return null;

        var languages = PublicSeoLanguages.Normalize(availableLanguages);

        var canonical = origin + candidate.Path;
        var currentLanguage = Locale.FromUri(canonical);

        // Spanish is the required primary commercial language.
        // A fallback-only page must not advertise itself.
        if (!languages.Contains("es", StringComparer.Ordinal) ||
            !languages.Contains(currentLanguage, StringComparer.Ordinal))
            return null;

        var alternates = new List<PublicSeoAlternate>();

        var canonicalUri = new Uri(canonical);

        // LanguagePath handles route translations.
        // Preserve the normalized SEO query independently.
        var pathOnly = origin + canonicalUri.AbsolutePath;

        foreach (var language in languages)
        {
            var localized =
                SiteLinks.LanguagePath(language, pathOnly) +
                canonicalUri.Query;

            var normalized = Normalize(origin + localized);

            if (normalized is null)
                return null;

            alternates.Add(new PublicSeoAlternate(
                language, origin + normalized.Path));
        }

        var spanish = alternates.Single(a => a.Language == "es");

        alternates.Add(new PublicSeoAlternate(
            "x-default", spanish.Url));

        return new PublicSeoLinkSet(canonical, alternates);
    }

    public static bool IsVerifiedPage(
        int requestedPage,
        int returnedPage,
        int pageSize,
        int total,
        int itemCount)
    {
        if (requestedPage < 1 ||
            requestedPage != returnedPage ||
            pageSize < 1 ||
            total < 0 ||
            itemCount < 0 ||
            itemCount > pageSize ||
            itemCount > total)
            return false;

        // A successfully loaded empty first page remains
        // a valid commercial landing page.
        if (requestedPage == 1 && total == 0)
            return itemCount == 0;

        var offset = ((long)requestedPage - 1) * pageSize;

        return offset < total &&
            itemCount > 0 &&
            itemCount <= total - offset;
    }

    private static bool IsIgnoredParameter(string key)
    {
        return key.StartsWith(
                "utm_", StringComparison.OrdinalIgnoreCase) ||
            key.Equals("gclid", StringComparison.OrdinalIgnoreCase) ||
            key.Equals("fbclid", StringComparison.OrdinalIgnoreCase) ||
            key.Equals("msclkid", StringComparison.OrdinalIgnoreCase) ||
            key.Equals("authError", StringComparison.OrdinalIgnoreCase);
    }
}


public sealed record PublicSeoAlternate(
    string Language,
    string Url);

public sealed record PublicSeoLinkSet(
    string Canonical,
    IReadOnlyList<PublicSeoAlternate> Alternates);
