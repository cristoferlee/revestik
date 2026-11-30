using Revestik.Public.Services;

namespace Revestik.Public;

/// <summary>
/// SEO eligibility is independent from the visitor-facing
/// language fallback. Only explicit, usable translations qualify.
/// </summary>
public static class PublicSeoLanguages
{
    private static readonly string[] Supported = ["es", "en", "de"];

    public static string[] Normalize(IEnumerable<string>? languages)
    {
        var available = (languages ?? [])
            .ToHashSet(StringComparer.Ordinal);

        return Supported.Where(available.Contains).ToArray();
    }

    private static bool HasText(string? value) =>
        !string.IsNullOrWhiteSpace(value);

    public static string[] ForProduct(ProductDto? product)
    {
        if (product is null || !product.IsPublished)
            return [];

        return Normalize(product.Translations
            .Where(t => HasText(t.Name) &&
                        HasText(t.Description))
            .Select(t => t.LanguageCode));
    }

    public static string[] ForCategory(CategoryDto? category)
    {
        if (category is null)
            return [];

        var available = new List<string>();

        if (HasText(category.NameEs) &&
            (HasText(category.DescriptionEs) ||
             HasText(category.HeroDescriptionEs)))
        {
            available.Add("es");
        }

        if (CategoryTranslationComplete(
            category,
            category.NameEn,
            category.DescriptionEn,
            category.HeroTitleEn,
            category.HeroDescriptionEn))
        {
            available.Add("en");
        }

        if (CategoryTranslationComplete(
            category,
            category.NameDe,
            category.DescriptionDe,
            category.HeroTitleDe,
            category.HeroDescriptionDe))
        {
            available.Add("de");
        }

        return Normalize(available);
    }

    public static string[] ForProject(ProjectDetailDto? project) =>
        Normalize(project?.AvailableLanguages);

    private static bool CategoryTranslationComplete(
        CategoryDto source,
        string? name,
        string? description,
        string? heroTitle,
        string? heroDescription)
    {
        return HasText(name) &&
            (HasText(description) || HasText(heroDescription)) &&
            (!HasText(source.DescriptionEs) || HasText(description)) &&
            (!HasText(source.HeroTitleEs) || HasText(heroTitle)) &&
            (!HasText(source.HeroDescriptionEs) || HasText(heroDescription));
    }
}
