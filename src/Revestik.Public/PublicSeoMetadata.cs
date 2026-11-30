using System.Text.RegularExpressions;
using Revestik.Public.Services;

namespace Revestik.Public;

public sealed record PublicSeoMeta(
    string Title,
    string? Description);

public static class PublicSeoMetadata
{
    public static PublicSeoMeta Editorial(
        string language, int page)
    {
        var original = PublicSeo.Get(language, page);

        return (page, language) switch
        {
            (1, "en") => new(
                "Architectural Projects in Costa Rica | REVESTIK",
                "Explore published projects, photographs and selected flooring and wall finishes in Costa Rica."),

            (1, "de") => new(
                "Projekte und Oberflächen in Costa Rica | REVESTIK",
                "Entdecken Sie veröffentlichte Projekte, Fotos und ausgewählte Boden- und Wandbeläge in Costa Rica."),

            (1, _) => new(
                "Proyectos y acabados en Costa Rica | REVESTIK",
                "Explorá proyectos publicados, fotografías y materiales para espacios residenciales y comerciales en Costa Rica."),

            (2, "en") => new(
                "Porcelain Tiles and Flooring in Costa Rica | REVESTIK",
                "Explore porcelain tiles, flooring and wall coverings for construction and renovation projects in Costa Rica."),

            (2, "de") => new(
                "Feinsteinzeug und Bodenbeläge in Costa Rica | REVESTIK",
                "Entdecken Sie Feinsteinzeug sowie Boden- und Wandbeläge für Bau- und Renovierungsprojekte in Costa Rica."),

            (2, _) => new(
                "Porcelanatos, pisos y revestimientos en Costa Rica | REVESTIK",
                "Explorá porcelanatos, pisos y revestimientos para construcción y remodelación. Conocé el catálogo y consultá opciones para tu proyecto."),

            (4, "en") => new(
                "About REVESTIK | Finishes in Parrita, Costa Rica",
                "Learn about REVESTIK, its approach to porcelain tiles, flooring and wall coverings, and its commercial service from Parrita, Puntarenas."),

            (4, "de") => new(
                "Über REVESTIK | Oberflächen in Parrita, Costa Rica",
                "Lernen Sie REVESTIK und das Angebot an Feinsteinzeug, Boden- und Wandbelägen in Parrita, Puntarenas, kennen."),

            (4, _) => new(
                "Sobre REVESTIK | Acabados en Parrita, Costa Rica",
                "Conocé REVESTIK y nuestro enfoque en porcelanatos, pisos y revestimientos para proyectos de construcción y remodelación."),

            (5, "en") => new(
                "Contact REVESTIK | Parrita, Costa Rica",
                "Contact REVESTIK about porcelain tiles, flooring and finishes for your project. Find our location and commercial contact details."),

            (5, "de") => new(
                "Kontakt zu REVESTIK | Parrita, Costa Rica",
                "Kontaktieren Sie REVESTIK zu Feinsteinzeug, Bodenbelägen und Oberflächen. Hier finden Sie Standort und Kontaktinformationen."),

            (5, _) => new(
                "Contacto y cotizaciones | REVESTIK Costa Rica",
                "Contactá a REVESTIK en Parrita, Puntarenas, para consultar por porcelanatos, pisos y acabados para tu proyecto."),

            _ => new(original.Title, original.Description)
        };
    }

    public static PublicSeoMeta Product(
        ProductDto? product, string language)
    {
        var text = product?.Text(language);

        var unavailable = language switch
        {
            "en" => "Product unavailable | REVESTIK",
            "de" => "Produkt nicht verfügbar | REVESTIK",
            _ => "Producto no disponible | REVESTIK"
        };

        return new(
            First(
                text?.SeoTitle,
                AutomaticTitle(text?.Name, product?.Brand))
                ?? unavailable,
            First(
                text?.SeoDescription,
                AutomaticDescription(text?.Description)));
    }

    public static PublicSeoMeta Category(
        CategoryDto? category, string language)
    {
        var unavailable = language switch
        {
            "en" => "Category unavailable | REVESTIK",
            "de" => "Kategorie nicht verfügbar | REVESTIK",
            _ => "Categoría no disponible | REVESTIK"
        };

        return new(
            AutomaticTitle(category?.Name(language), null)
                ?? unavailable,
            AutomaticDescription(
                First(
                    category?.Description(language),
                    category?.HeroDescription(language))));
    }

    public static string? ProductImage(ProductDto? product)
    {
        var cover = product?.Images.FirstOrDefault(
            i => i.Role == "ProductCover" && i.Id > 0);

        return cover is null
            ? null
            : $"/media/catalog/{cover.Id}";
    }

    public static string? CategoryImage(
        CategoryDetailDto? category)
    {
        var hero = category?.Images.FirstOrDefault(
            i => i.Role == "CategoryHeroPrimary" && i.Id > 0);

        if (hero is null)
            return null;

        if (hero.ContentType == "image/gif")
        {
            return hero.FallbackImageId is int fallback &&
                fallback > 0
                ? $"/media/catalog/{fallback}"
                : null;
        }

        return $"/media/catalog/{hero.Id}";
    }

    public static string? ProjectImage(ProjectDetailDto? project)
    {
        var cover = project?.Photos.FirstOrDefault(
            i => i.Role == "ProjectCover" && i.Id > 0);

        return cover is null
            ? null
            : $"/api/public/projects/images/{cover.Id}";
    }

    public static string? SocialImage(
        string canonical, string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) ||
            !Regex.IsMatch(imagePath,
                @"\A/(?:media/catalog/[1-9][0-9]*|api/public/projects/images/[1-9][0-9]*|media/(?:home-hero|finishes-hero)/[1-3])\z"))
        {
            return null;
        }

        if (!Uri.TryCreate(
            canonical, UriKind.Absolute, out var uri))
            return null;

        return uri.GetLeftPart(UriPartial.Authority) + imagePath;
    }

    private static string? First(params string?[] values) =>
        values.FirstOrDefault(
            value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private const int AutomaticTitleLimit = 180;
    private const int AutomaticDescriptionLimit = 160;
    private const string BrandSuffix = " | REVESTIK";

    private static string? AutomaticTitle(
        string? productName, string? manufacturer)
    {
        var name = NormalizeWhitespace(productName);

        if (name is null)
            return null;

        if (name.EndsWith(
            BrandSuffix, StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^BrandSuffix.Length].TrimEnd();
        }

        if (string.Equals(
            name, "REVESTIK", StringComparison.OrdinalIgnoreCase))
        {
            return "REVESTIK";
        }

        var brand = NormalizeWhitespace(manufacturer);

        var budget = AutomaticTitleLimit - BrandSuffix.Length;

        // Include the manufacturer only when it adds useful
        // information and fits without sacrificing the product name.
        if (brand is not null &&
            !string.Equals(
                brand, "REVESTIK",
                StringComparison.OrdinalIgnoreCase) &&
            !name.Contains(
                brand, StringComparison.OrdinalIgnoreCase))
        {
            var candidate = name + " - " + brand;

            if (candidate.Length <= budget)
                name = candidate;
        }

        return LimitText(name, budget) + BrandSuffix;
    }

    private static string? AutomaticDescription(string? value)
    {
        var text = NormalizeWhitespace(value);

        return text is null
            ? null
            : LimitText(text, AutomaticDescriptionLimit);
    }

    private static string? NormalizeWhitespace(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return Regex.Replace(value.Trim(), @"\s+", " ");
    }

    private static string LimitText(string value, int limit)
    {
        if (value.Length <= limit)
            return value;

        // Reserve one character for the ellipsis.
        // Never split a Unicode text element.
        var boundaries =
            System.Globalization.StringInfo
                .ParseCombiningCharacters(value);

        var index = Array.BinarySearch(boundaries, limit - 1);

        if (index < 0)
            index = ~index - 1;

        var end = boundaries[Math.Max(0, index)];

        var prefix = value[..end].TrimEnd();

        // Prefer a word boundary when it does not discard
        // an excessive amount of useful product information.
        var space = prefix.LastIndexOf(' ');

        if (space >= limit / 2)
            prefix = prefix[..space];

        return prefix + "\u2026";
    }


}
