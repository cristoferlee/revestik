using System.Text.Encodings.Web;
using System.Text.Json;
using Revestik.Public.Services;

namespace Revestik.Public;

/// <summary>
/// Structured data derived from verified public content.
/// No inventory, operational records or additional HTTP queries.
/// </summary>
public static class PublicSeoStructuredData
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        // Never use UnsafeRelaxedJsonEscaping for inline scripts.
        Encoder = JavaScriptEncoder.Default
    };

    public static string? Build(
        string canonical,
        string? title,
        string? description,
        string? imagePath = null,
        ProductDto? product = null,
        ProjectDetailDto? project = null)
    {
        if (string.IsNullOrWhiteSpace(title) ||
            string.IsNullOrWhiteSpace(description) ||
            !Uri.TryCreate(canonical, UriKind.Absolute, out var uri) ||
            !string.IsNullOrEmpty(uri.Fragment) ||
            PublicSeoUrls.Normalize(canonical) is null)
        {
            return null;
        }

        var origin = PublicSeoUrls.ValidatedPublicOrigin(
            uri.GetLeftPart(UriPartial.Authority));

        if (origin is null)
            return null;

        var language = Locale.FromUri(canonical);
        var section = SiteLinks.PageFromUri(canonical);

        var segments = uri.AbsolutePath.Trim('/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        var isHome = segments.Length == 1;
        var isProduct = section == 2 && segments.Length == 3;
        var isProject = section == 1 && segments.Length == 3;

        if (isProduct &&
            (product is null ||
             !product.IsPublished ||
             product.Slug != segments[2] ||
             !PublicSeoLanguages.ForProduct(product)
                 .Contains(language)))
        {
            return null;
        }

        if (isProject &&
            (project is null ||
             project.Slug != segments[2] ||
             !PublicSeoLanguages.ForProject(project)
                 .Contains(language)))
        {
            return null;
        }

        var organizationId = origin + "/#organization";
        var websiteId = origin + "/#website";
        var pageId = canonical + "#webpage";

        var graph = new List<Dictionary<string, object>>();

        if (isHome)
        {
            var organization = Node(
                "Organization", organizationId);

            organization["name"] = "REVESTIK";
            organization["url"] = origin + "/";

            organization["email"] =
                PublicContactDetails.Email;

            organization["telephone"] = "+50661682122";

            organization["address"] =
                new Dictionary<string, object>
                {
                    ["@type"] = "PostalAddress",
                    ["streetAddress"] =
                        PublicContactDetails.StreetAddress,
                    ["addressLocality"] = "Parrita",
                    ["addressRegion"] = "Puntarenas",
                    ["addressCountry"] = "CR"
                };

            graph.Add(organization);

            var website = Node("WebSite", websiteId);

            website["name"] = "REVESTIK";
            website["url"] = origin + "/";
            website["inLanguage"] =
                new[] { "es", "en", "de" };

            website["publisher"] =
                Reference(organizationId);

            graph.Add(website);
        }

        var pageType = section switch
        {
            1 when !isProject => "CollectionPage",
            2 when !isProduct => "CollectionPage",
            4 => "AboutPage",
            5 => "ContactPage",
            _ => "WebPage"
        };

        var page = Node(pageType, pageId);

        page["url"] = canonical;
        page["name"] = title.Trim();
        page["description"] = description.Trim();
        page["inLanguage"] = language;
        page["isPartOf"] = Reference(websiteId);
        page["publisher"] = Reference(organizationId);

        var image = PublicSeoMetadata.SocialImage(
            canonical, imagePath);

        if (image is not null)
            page["image"] = image;

        graph.Add(page);

        if (isProduct && product is not null)
        {
            var translation = product.Text(language);

            if (translation is null ||
                string.IsNullOrWhiteSpace(translation.Name))
            {
                return null;
            }

            var entityId = origin +
                SiteLinks.LanguagePath("es", canonical) +
                "#product";

            var entity = Node("Product", entityId);

            entity["url"] = canonical;
            entity["name"] = translation.Name.Trim();

            AddText(entity, "description",
                translation.Description);

            if (!string.IsNullOrWhiteSpace(product.Brand))
            {
                entity["brand"] =
                    new Dictionary<string, object>
                    {
                        ["@type"] = "Brand",
                        ["name"] = product.Brand.Trim()
                    };
            }

            SetEntityImages(
                entity,
                origin,
                "/media/catalog/",
                product.Images
                    .Where(i => i.Role is
                        "ProductCover" or "ProductGallery")
                    .OrderBy(i => i.Role == "ProductCover" ? 0 : 1)
                    .ThenBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.Id));

            // Prices and quantities require commercial confirmation.
            // Do not fabricate offers, availability or reviews.

            page["mainEntity"] = Reference(entityId);
            graph.Add(entity);
        }

        if (isProject && project is not null)
        {
            var entityId = origin +
                SiteLinks.LanguagePath("es", canonical) +
                "#project";

            var entity = Node("CreativeWork", entityId);

            entity["url"] = canonical;
            entity["name"] = project.Name.Trim();
            entity["description"] = project.Description.Trim();
            entity["inLanguage"] = language;

            SetEntityImages(
                entity,
                origin,
                "/api/public/projects/images/",
                project.Photos
                    .Where(i => i.Role is
                        "ProjectCover" or "ProjectGallery")
                    .OrderBy(i => i.Role == "ProjectCover" ? 0 : 1)
                    .ThenBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.Id));

            page["mainEntity"] = Reference(entityId);
            graph.Add(entity);
        }

        return JsonSerializer.Serialize(
            new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org",
                ["@graph"] = graph
            },
            JsonOptions);
    }

    private static void SetEntityImages(
        Dictionary<string, object> entity,
        string origin,
        string pathPrefix,
        IEnumerable<int> imageIds)
    {
        // Only actual images supplied by the verified public DTO.
        // Keep the existing canonical media routes.
        var images = imageIds
            .Where(id => id > 0)
            .Distinct()
            .Take(5)
            .Select(id => origin + pathPrefix +
                id.ToString(
                    System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();

        if (images.Length == 1)
            entity["image"] = images[0];

        else if (images.Length > 1)
            entity["image"] = images;
    }

    private static Dictionary<string, object> Node(
        string type,
        string id) => new()
    {
        ["@type"] = type,
        ["@id"] = id
    };

    private static Dictionary<string, object> Reference(
        string id) => new()
    {
        ["@id"] = id
    };

    private static void AddText(
        Dictionary<string, object> node,
        string key,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            node[key] = value.Trim();
    }
}
