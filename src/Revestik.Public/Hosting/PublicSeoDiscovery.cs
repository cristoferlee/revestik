using System.Text;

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

    public static IEndpointRouteBuilder MapRevestikSeoDiscovery(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/robots.txt", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";

            return Results.Text(
                PrelaunchRobots,
                "text/plain",
                Encoding.UTF8);
        }).AllowAnonymous();

        // The sitemap is intentionally unavailable until indexing
        // receives explicit launch approval. No database access.
        endpoints.MapGet("/sitemap.xml", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";

            return Results.NotFound();
        }).AllowAnonymous();

        return endpoints;
    }
}
