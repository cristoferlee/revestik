using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Revestik.Public.Hosting;

/// <summary>
/// Centralized search-engine indexing protection. Commercial indexing requires
/// explicit production configuration and verified public content.
/// This policy is not an authorization or access-control mechanism.
/// </summary>
public static class PublicSeoPolicy
{
    public const string RobotsHeader = "X-Robots-Tag";
    public const string PrelaunchDirective = "noindex";
    public const string RestrictedDirective = "noindex, nofollow";
    public const string IndexableHtmlDirective = "index,follow";

    private static readonly object HtmlDecisionKey = new();
    private sealed record HtmlDecision(string Directive, string? VerifiedCanonical);

    public static string HtmlDirective(
        bool knownPublicRoute,
        bool isEditingSite,
        int? statusCode)
    {
        return knownPublicRoute &&
            !isEditingSite &&
            statusCode == StatusCodes.Status200OK
                ? "noindex,follow"
                : "noindex,nofollow";
    }

    public static bool UsesResolvedHead(
        string currentUri, PublicSeoIndexingConfiguration configuration)
    {
        if (PublicSeoResponse.UsesResolvedHead(currentUri))
            return true;

        // Preserve the original prelaunch head placement. In commercial mode,
        // project details also need their resolved publication/language evidence.
        if (!configuration.CanEnableCommercialIndexing ||
            !Uri.TryCreate(currentUri, UriKind.Absolute, out var uri))
            return false;

        var pathOnly = uri.GetLeftPart(UriPartial.Path);
        return PublicSeoUrls.Normalize(pathOnly) is not null &&
            SiteLinks.PageFromUri(pathOnly) == 1;
    }

    public static string ResolveHtmlDirective(
        PublicSeoIndexingConfiguration configuration,
        HttpContext? context,
        bool knownPublicRoute,
        bool isEditingSite,
        int? statusCode,
        string? verifiedCanonical)
    {
        // Preserve the existing prelaunch directive exactly, including
        // authenticated and filtered pages, until explicitly opted in.
        if (!configuration.CanEnableCommercialIndexing)
            return HtmlDirective(knownPublicRoute, isEditingSite, statusCode);

        var directive = HtmlDirective(knownPublicRoute,
            isEditingSite || IsAuthenticated(context), statusCode);

        if (directive == "noindex,follow" &&
            context is not null && !context.Response.HasStarted &&
            verifiedCanonical is not null &&
            string.Equals(verifiedCanonical,
                EligibleCanonical(configuration, context), StringComparison.Ordinal) &&
            string.IsNullOrEmpty(context.Response.Headers[RobotsHeader].ToString()))
        {
            directive = IndexableHtmlDirective;
        }

        // Request-local proof supplied only by the SSR head of verified content.
        // A bare 200, route name, or cached header cannot grant eligibility.
        if (context is not null && !context.Response.HasStarted)
            context.Items[HtmlDecisionKey] = new HtmlDecision(directive, verifiedCanonical);

        return directive;
    }

    private static bool IsAuthenticated(HttpContext? context) =>
        context?.User.Identities.Any(identity => identity.IsAuthenticated) == true;

    private static string? EligibleCanonical(
        PublicSeoIndexingConfiguration configuration, HttpContext context)
    {
        var request = context.Request;
        var origin = configuration.PublicOrigin;
        if (origin is null || !HasCommercialRequestBoundary(configuration, context) ||
            PublicSeoResponse.ResolvedStatus(context) != StatusCodes.Status200OK ||
            request.Query.ContainsKey("edit") || request.Query.ContainsKey("authError"))
            return null;

        var candidate = PublicSeoUrls.Normalize(origin +
            request.Path.ToUriComponent() + request.QueryString.ToUriComponent());
        return candidate is null ? null : origin + candidate.Path;
    }

    private static bool HasCommercialRequestBoundary(
        PublicSeoIndexingConfiguration configuration, HttpContext context)
    {
        var request = context.Request;
        var origin = configuration.PublicOrigin;
        return configuration.CanEnableCommercialIndexing && origin is not null &&
            !IsAuthenticated(context) &&
            (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) &&
            request.IsHttps && !request.PathBase.HasValue &&
            string.Equals(request.Host.Host, new Uri(origin).Host,
                StringComparison.OrdinalIgnoreCase) &&
            (request.Host.Port is null or 443);
    }

    // These exact endpoint identities were reviewed against the existing
    // published-only readers, visibility checks and active-media storage.
    // Do not infer eligibility from a URL prefix or a 200 response alone.
    // A new media endpoint requires a separate publication-boundary review.
    private static bool IsVerifiedPublicImage(
        PublicSeoIndexingConfiguration configuration, HttpContext context)
    {
        var request = context.Request;
        var response = context.Response;
        if (!HasCommercialRequestBoundary(configuration, context) ||
            response.StatusCode != StatusCodes.Status200OK ||
            response.ContentLength is null or <= 0 or > (5 * 1024 * 1024) ||
            response.Headers.ContainsKey("Content-Disposition") ||
            context.GetEndpoint() is not RouteEndpoint endpoint ||
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null ||
            endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Count != 0)
            return false;

        var pattern = endpoint.RoutePattern.RawText?.TrimStart('/');
        var path = request.Path.Value;
        var contentType = response.ContentType;
        var isCatalog = pattern is "media/catalog/{id:int}" or
            "api/public/catalog/images/{id:int}";
        if (contentType is not ("image/jpeg" or "image/png" or "image/webp") &&
            !(isCatalog && contentType == "image/gif"))
            return false;

        // Only the Solutions hero has a versioned public image URL. Other
        // query variants, including editor flags, remain non-indexable.
        if (request.QueryString.HasValue &&
            !(pattern == "api/public/site/solutions-sections/hero/media" &&
              request.Query.Count == 1 &&
              request.Query.TryGetValue("v", out var version) &&
              version.Count == 1 &&
              version.ToString().Length is > 0 and <= 128))
            return false;

        return pattern switch
        {
            "media/catalog/{id:int}" => MatchesImageNumber(context, "/media/catalog/", "id"),
            "api/public/catalog/images/{id:int}" => MatchesImageNumber(context, "/api/public/catalog/images/", "id"),
            "api/public/projects/images/{id:int}" => MatchesImageNumber(context, "/api/public/projects/images/", "id"),
            "media/home-hero/{slot:int}" => MatchesImageNumber(context, "/media/home-hero/", "slot", 3),
            "media/finishes-hero/{slot:int}" => MatchesImageNumber(context, "/media/finishes-hero/", "slot", 3),
            "api/public/site/home-hero/media/{slot:int}" => MatchesImageNumber(context, "/api/public/site/home-hero/media/", "slot", 3),
            "api/public/site/finishes-hero/media/{slot:int}" => MatchesImageNumber(context, "/api/public/site/finishes-hero/media/", "slot", 3),
            "media/home-solutions" => path == "/media/home-solutions",
            "api/public/site/home-sections/solutions/media" => path == "/api/public/site/home-sections/solutions/media",
            "api/public/site/solutions-sections/hero/media" => path == "/api/public/site/solutions-sections/hero/media",
            _ => false
        };
    }

    private static bool MatchesImageNumber(HttpContext context,
        string prefix, string routeKey, int maximum = int.MaxValue)
    {
        var text = Convert.ToString(context.Request.RouteValues[routeKey],
            CultureInfo.InvariantCulture);
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture,
                out var number) && number > 0 && number <= maximum &&
            string.Equals(context.Request.Path.Value,
                prefix + number.ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal);
    }

    // Keep the existing registration entry point for both executable hosts.
    public static IApplicationBuilder UseRevestikPrelaunchNoIndex(
        this IApplicationBuilder app)
    {
        var configuration = app.ApplicationServices
            .GetRequiredService<PublicSeoIndexingConfiguration>();

        return app.Use(async (context, next) =>
        {
            // Register before downstream middleware so the policy also
            // applies to short-circuited and cached HTTP responses.
            context.Response.OnStarting(() =>
            {
                var existing = context.Response.Headers[RobotsHeader].ToString();

                // Preserve explicit stricter editor/error protection.
                if (string.Equals(existing, RestrictedDirective,
                    StringComparison.OrdinalIgnoreCase))
                    return Task.CompletedTask;

                if (configuration.CanEnableCommercialIndexing &&
                    context.Items.TryGetValue(HtmlDecisionKey, out var value) &&
                    value is HtmlDecision decision)
                {
                    if (decision.Directive == IndexableHtmlDirective &&
                        decision.VerifiedCanonical is not null &&
                        string.IsNullOrEmpty(existing) &&
                        string.Equals(decision.VerifiedCanonical,
                            EligibleCanonical(configuration, context), StringComparison.Ordinal) &&
                        string.Equals(context.Response.ContentType?.Split(';')[0].Trim(),
                            "text/html", StringComparison.OrdinalIgnoreCase))
                    {
                        // No blocking HTTP directive for verified HTML. The
                        // single robots meta tag already declares index,follow.
                        return Task.CompletedTask;
                    }

                    if (decision.Directive == "noindex,nofollow")
                    {
                        context.Response.Headers[RobotsHeader] = RestrictedDirective;
                        return Task.CompletedTask;
                    }
                }

                // The audited public image endpoint already completed its
                // visibility, active-file and response validation. Never
                // remove an explicit downstream robots restriction.
                if (string.IsNullOrEmpty(existing) &&
                    IsVerifiedPublicImage(configuration, context))
                    return Task.CompletedTask;

                context.Response.Headers[RobotsHeader] = PrelaunchDirective;
                return Task.CompletedTask;
            });

            await next(context);
        });
    }
}
