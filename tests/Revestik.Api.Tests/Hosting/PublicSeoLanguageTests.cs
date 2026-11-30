using Revestik.Public;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoLanguageTests
{
    [Fact]
    public void Normalize_RestrictsAndOrdersLanguages()
    {
        Assert.Equal(
            new[] { "es", "en", "de" },
            PublicSeoLanguages.Normalize(
                ["de", "fr", "en", "es", "en"]));
    }

    [Fact]
    public void Product_RequiresExplicitNameAndDescription()
    {
        var product = new ProductDto
        {
            IsPublished = true,
            Translations =
            [
                new()
                {
                    LanguageCode = "es",
                    Name = "Porcelanato",
                    Description = "Acabado mate"
                },
                new()
                {
                    LanguageCode = "en",
                    Name = "Porcelain tile",
                    Description = "Matte finish"
                },
                new()
                {
                    LanguageCode = "de",
                    Name = "Feinsteinzeug",
                    Description = " "
                }
            ]
        };

        Assert.Equal(
            new[] { "es", "en" },
            PublicSeoLanguages.ForProduct(product));

        product.IsPublished = false;

        Assert.Empty(
            PublicSeoLanguages.ForProduct(product));
    }

    [Fact]
    public void Category_RejectsFallbackOnlyTranslations()
    {
        var category = new CategoryDto
        {
            NameEs = "Pisos",
            DescriptionEs = "Acabados para pisos",
            HeroTitleEs = "Pisos modernos",
            NameEn = "Flooring",
            DescriptionEn = "Floor finishes",
            HeroTitleEn = "Modern flooring",
            NameDe = "Bodenbelage"
        };

        Assert.Equal(
            new[] { "es", "en" },
            PublicSeoLanguages.ForCategory(category));

        category.HeroTitleEn = null;

        Assert.Equal(
            new[] { "es" },
            PublicSeoLanguages.ForCategory(category));
    }

    [Fact]
    public void Project_UsesOnlyReportedLanguages()
    {
        var project = new ProjectDetailDto
        {
            AvailableLanguages = ["en", "es", "fr"]
        };

        Assert.Equal(
            new[] { "es", "en" },
            PublicSeoLanguages.ForProject(project));

        Assert.Empty(
            PublicSeoLanguages.ForProject(new ProjectDetailDto()));
    }

    [Fact]
    public void Product_HreflangIsReciprocal()
    {
        const string origin = "https://revestikcr.com";

        var spanish = PublicSeoUrls.ForVerifiedContent(
            origin + "/es/acabados/porcelanato",
            origin, ["es", "en"]);

        var english = PublicSeoUrls.ForVerifiedContent(
            origin + "/en/finishes/porcelanato",
            origin, ["es", "en"]);

        Assert.NotNull(spanish);
        Assert.NotNull(english);

        Assert.Equal(
            spanish.Alternates.ToArray(),
            english.Alternates.ToArray());

        Assert.Equal(
            origin + "/es/acabados/porcelanato",
            spanish.Canonical);

        Assert.Equal(
            origin + "/en/finishes/porcelanato",
            english.Canonical);

        Assert.Collection(spanish.Alternates,
            item => Assert.Equal("es", item.Language),
            item => Assert.Equal("en", item.Language),
            item => Assert.Equal("x-default", item.Language));

        Assert.DoesNotContain(
            spanish.Alternates,
            x => x.Language == "de");

        Assert.Equal(
            spanish.Canonical,
            spanish.Alternates.Single(
                x => x.Language == "x-default").Url);
    }

    [Fact]
    public void CategoryPagination_PreservesEquivalentPage()
    {
        const string origin = "https://revestikcr.com";

        var links = PublicSeoUrls.ForVerifiedContent(
            origin + "/es/acabados/categoria/pisos?page=2",
            origin, ["es", "en", "de"]);

        Assert.NotNull(links);

        Assert.Equal(
            origin + "/en/finishes/category/pisos?page=2",
            links.Alternates.Single(
                x => x.Language == "en").Url);

        Assert.Equal(
            origin + "/de/oberflaechen/kategorie/pisos?page=2",
            links.Alternates.Single(
                x => x.Language == "de").Url);
    }

    [Fact]
    public void Project_PreservesLocalizedRoute()
    {
        const string origin = "https://revestikcr.com";

        var links = PublicSeoUrls.ForVerifiedContent(
            origin + "/es/proyectos/hotel",
            origin, ["es", "de"]);

        Assert.NotNull(links);

        Assert.Equal(
            origin + "/de/projekte/hotel",
            links.Alternates.Single(
                x => x.Language == "de").Url);
    }

    [Fact]
    public void FallbackOnlyLanguage_DoesNotAdvertiseCanonical()
    {
        Assert.Null(PublicSeoUrls.ForVerifiedContent(
            "https://localhost/de/oberflaechen/porcelanato",
            "https://revestikcr.com",
            ["es", "en"]));
    }

    [Fact]
    public void MissingSpanishPrimary_FailsClosed()
    {
        Assert.Null(PublicSeoUrls.ForVerifiedContent(
            "https://localhost/en/finishes/porcelanato",
            "https://revestikcr.com",
            ["en"]));
    }

    [Theory]
    [InlineData("/es/carrito")]
    [InlineData("/es/acabados?search=marmol")]
    [InlineData("/es/acabados?edit=1")]
    [InlineData("/es/acabados?page=2&page=3")]
    public void UnsupportedUrls_DoNotAdvertiseMetadata(string path)
    {
        Assert.Null(PublicSeoUrls.ForVerifiedContent(
            "https://localhost" + path,
            "https://revestikcr.com",
            ["es", "en", "de"]));
    }
}
