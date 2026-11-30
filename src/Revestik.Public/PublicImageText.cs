using Revestik.Public.Services;

namespace Revestik.Public;

/// <summary>
/// Accessible image descriptions based exclusively on existing
/// public content. No additional queries or invented attributes.
/// </summary>
public static class PublicImageText
{
    public static string ForProduct(
        ProductDto product,
        ImageDto? image,
        string language)
    {
        var localizedName = product.Translations
            .FirstOrDefault(t => t.LanguageCode == language)?.Name;

        var spanishName = product.Translations
            .FirstOrDefault(t => t.LanguageCode == "es")?.Name;

        return First(
            LocalizedAlt(image, language),
            localizedName,
            image?.AltEs,
            spanishName);
    }

    public static string ForCategory(
        CategoryDto category,
        ImageDto image,
        string language)
    {
        var localizedName = language switch
        {
            "en" => category.NameEn,
            "de" => category.NameDe,
            _ => category.NameEs
        };

        return First(
            LocalizedAlt(image, language),
            localizedName,
            image.AltEs,
            category.NameEs);
    }

    public static string ForProject(
        string? imageAlt,
        string? projectName)
        => First(imageAlt, projectName);

    private static string? LocalizedAlt(
        ImageDto? image, string language)
        => language switch
        {
            "en" => image?.AltEn,
            "de" => image?.AltDe,
            _ => image?.AltEs
        };

    private static string First(params string?[] values)
        => values.FirstOrDefault(
            value => !string.IsNullOrWhiteSpace(value))
                ?.Trim() ?? string.Empty;
}
