using Microsoft.AspNetCore.Http;

namespace Revestik.Public.Hosting;

/// <summary>
/// Applies public content status before SSR sends the response.
/// No additional content queries are performed.
/// </summary>
public static class PublicSeoResponse
{
    private static readonly object PendingNotFoundKey = new();

    public static int? ResolvedStatus(HttpContext? context)
    {
        if (context is null)
            return null;

        if (context.Response.StatusCode ==
            StatusCodes.Status200OK &&
            context.Items.ContainsKey(PendingNotFoundKey))
        {
            return StatusCodes.Status404NotFound;
        }

        return context.Response.StatusCode;
    }

    public static void ApplyError(
        HttpContext? context,
        bool unavailable)
    {
        if (context is null ||
            context.Response.HasStarted ||
            context.Response.StatusCode != StatusCodes.Status200OK)
            return;

        if (unavailable)
        {
            context.Response.StatusCode =
                StatusCodes.Status503ServiceUnavailable;
        }
        else if (!context.Items.ContainsKey(PendingNotFoundKey))
        {
            // ASP.NET Core 10 may discard an unhandled 404 SSR
            // document before flushing its HTML.
            // Preserve the resolved status during rendering and
            // apply the actual HTTP status before sending headers.
            context.Items[PendingNotFoundKey] = true;

            context.Response.OnStarting(() =>
            {
                if (context.Response.StatusCode ==
                    StatusCodes.Status200OK)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status404NotFound;
                }

                return Task.CompletedTask;
            });
        }

        context.Response.Headers[PublicSeoPolicy.RobotsHeader] =
            PublicSeoPolicy.RestrictedDirective;

        context.Response.Headers.CacheControl = "private, no-store";
    }

    public static void ApplyPageStatus(
        HttpContext? context,
        int requestedPage,
        int returnedPage,
        int pageSize,
        int total,
        int itemCount)
    {
        if (requestedPage < 1)
        {
            ApplyError(context, unavailable: false);
            return;
        }

        if (pageSize > 0 && total >= 0 &&
            requestedPage > 1 &&
            ((long)requestedPage - 1) * pageSize >= total)
        {
            ApplyError(context, unavailable: false);
            return;
        }

        // Invalid upstream pagination is an availability problem,
        // not evidence that the requested content does not exist.
        if (!PublicSeoUrls.IsVerifiedPage(
            requestedPage, returnedPage,
            pageSize, total, itemCount))
        {
            ApplyError(context, unavailable: true);
        }
    }

    public static bool RejectMalformedListingQuery(HttpContext context)
    {
        var request = context.Request;

        if (!HttpMethods.IsGet(request.Method) &&
            !HttpMethods.IsHead(request.Method))
            return false;

        var path = request.Path.Value?.TrimEnd('/');
        var parts = path?.Trim('/').Split('/');

        if (parts is not { Length: 2 or 4 })
            return false;

        var language = parts[0].ToLowerInvariant();

        if (language is not ("es" or "en" or "de"))
            return false;

        var finishesPath = SiteLinks.Path(language, 2);
        var projectsPath = SiteLinks.Path(language, 1);

        var categorySegment = language switch
        {
            "en" => "category",
            "de" => "kategorie",
            _ => "categoria"
        };

        var finishes = string.Equals(
            path, finishesPath, StringComparison.OrdinalIgnoreCase);

        var projects = string.Equals(
            path, projectsPath, StringComparison.OrdinalIgnoreCase);

        var category = parts.Length == 4 &&
            string.Equals(
                "/" + parts[0] + "/" + parts[1],
                finishesPath,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                parts[2], categorySegment,
                StringComparison.OrdinalIgnoreCase);

        if (!finishes && !projects && !category)
            return false;

        var status = StatusCodes.Status200OK;

        // Reject malformed, repeated or overflowing page values
        // before Razor's query binding can throw.
        if (request.Query.TryGetValue("page", out var page) &&
            (page.Count != 1 ||
             !int.TryParse(
                page.ToString(),
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out _)))
        {
            status = StatusCodes.Status404NotFound;
        }
        else
        {
            string[] keys = finishes
                ? ["categoryId", "subcategoryId"]
                : category ? ["subcategoryId"] : [];

            foreach (var key in keys)
            {
                if (request.Query.TryGetValue(key, out var value) &&
                    (value.Count != 1 ||
                     !int.TryParse(
                        value.ToString(),
                        System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out _)))
                {
                    status = StatusCodes.Status400BadRequest;
                    break;
                }
            }
        }

        if (status == StatusCodes.Status200OK)
            return false;

        context.Response.StatusCode = status;

        context.Response.Headers[PublicSeoPolicy.RobotsHeader] =
            PublicSeoPolicy.RestrictedDirective;

        context.Response.Headers.CacheControl = "private, no-store";

        return true;
    }

    public static bool UsesResolvedHead(string currentUri)
    {
        if (!Uri.TryCreate(
            currentUri, UriKind.Absolute, out var uri))
            return false;

        var pathOnly = uri.GetLeftPart(UriPartial.Path);
        var candidate = PublicSeoUrls.Normalize(pathOnly);

        var section = SiteLinks.PageFromUri(pathOnly);

        return candidate is not null &&
            (section == 2 ||
             (section == 1 &&
              !candidate.RequiresContentVerification));
    }
}
