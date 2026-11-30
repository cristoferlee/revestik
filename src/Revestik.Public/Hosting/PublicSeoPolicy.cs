using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Revestik.Public.Hosting;

/// <summary>
/// Centralized prelaunch search-engine indexing protection.
/// Commercial indexing requires a separate reviewed release decision.
/// This policy is not an authorization or access-control mechanism.
/// </summary>
public static class PublicSeoPolicy
{
    public const string RobotsHeader = "X-Robots-Tag";
    public const string PrelaunchDirective = "noindex";
    public const string RestrictedDirective = "noindex, nofollow";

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

    public static IApplicationBuilder UseRevestikPrelaunchNoIndex(
        this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            // Register before downstream middleware so the policy also
            // applies to short-circuited and cached HTTP responses.
            context.Response.OnStarting(() =>
            {
                var existing = context.Response
                    .Headers[RobotsHeader].ToString();

                // Preserve the existing stricter editor protection.
                if (!string.Equals(
                    existing,
                    RestrictedDirective,
                    StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Headers[RobotsHeader] =
                        PrelaunchDirective;
                }

                return Task.CompletedTask;
            });

            await next(context);
        });
    }
}
