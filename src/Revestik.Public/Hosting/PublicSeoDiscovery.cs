using System.Text;
using Microsoft.Extensions.DependencyInjection;

namespace Revestik.Public.Hosting;

public static class PublicSeoDiscovery
{
    public const string PrelaunchRobots =
        "User-agent: *\n" +
        "Allow: /\n" +
        "Disallow: /administracion\n" +
        "Disallow: /api/\n" +
        "Allow: /api/public/catalog/images/\n" +
        "Allow: /api/public/projects/images/\n";

    // Match the audited public editorial media endpoints, not the JSON API.
    private const string CommercialMediaRobots =
        "Allow: /api/public/site/home-hero/media/\n" +
        "Allow: /api/public/site/finishes-hero/media/\n" +
        "Allow: /api/public/site/home-sections/solutions/media\n" +
        "Allow: /api/public/site/solutions-sections/hero/media\n";

    public static IEndpointRouteBuilder MapRevestikSeoDiscovery(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/robots.txt", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";

            var origin = CommercialOrigin(context);
            // Checking service registration must not instantiate a content
            // reader or query SQL. The standalone host has no sitemap source.
            var robots = origin is not null &&
                context.RequestServices.GetRequiredService<IServiceProviderIsService>()
                    .IsService(typeof(IPublicSeoSitemapSource))
                ? PrelaunchRobots + CommercialMediaRobots + "\nSitemap: " + origin + "/sitemap.xml\n"
                : PrelaunchRobots;

            return Results.Text(robots, "text/plain", Encoding.UTF8);
        }).AllowAnonymous();

        endpoints.MapGet("/sitemap.xml", async Task<IResult> (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";

            var origin = CommercialOrigin(context);
            if (origin is null)
                return Results.NotFound();

            var source = context.RequestServices.GetService<IPublicSeoSitemapSource>();
            if (source is null)
                return Results.NotFound();

            try
            {
                var xml = await source.BuildAsync(origin, context.RequestAborted);
                if (!string.IsNullOrWhiteSpace(xml))
                    return Results.Text(xml, "application/xml", Encoding.UTF8);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // No partial XML or exception details leave the server.
                context.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(typeof(PublicSeoDiscovery).FullName!)
                    .LogError(exception, "Public sitemap generation failed.");
            }

            context.Response.Headers.RetryAfter = "60";
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous();

        return endpoints;
    }

    private static string? CommercialOrigin(HttpContext context)
    {
        var configuration = context.RequestServices
            .GetRequiredService<PublicSeoIndexingConfiguration>();
        var request = context.Request;
        var origin = configuration.PublicOrigin;

        // Use the validated deployment origin, never a client-supplied host to
        // construct sitemap URLs. Match the commercial SEO host boundary.
        return configuration.CanEnableCommercialIndexing && origin is not null &&
            request.IsHttps && !request.PathBase.HasValue &&
            string.Equals(request.Host.Host, new Uri(origin).Host,
                StringComparison.OrdinalIgnoreCase) &&
            (request.Host.Port is null or 443)
            ? origin : null;
    }
}
