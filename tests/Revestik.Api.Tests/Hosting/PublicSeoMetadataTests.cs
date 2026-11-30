using Revestik.Public;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoMetadataTests
{
    [Theory]
    [InlineData("es", "Porcelanato Calacatta", "Acabado pulido")]
    [InlineData("en", "Calacatta porcelain tile", "Polished finish")]
    [InlineData("de", "Calacatta Feinsteinzeug", "Polierte Oberflaeche")]
    public void Product_GeneratesMetadataFromActualTranslation(
        string language, string name, string description)
    {
        var product = CreateProduct(name, description, language);

        var metadata = PublicSeoMetadata.Product(product, language);

        Assert.Equal(name + " | REVESTIK", metadata.Title);
        Assert.Equal(description, metadata.Description);
    }

    [Fact]
    public void Product_CustomMetadataAlwaysTakesPriority()
    {
        var product = CreateProduct("Calacatta", "Acabado mate");

        product.Brand = "Fabricante";
        product.Translations[0].SeoTitle = "Titulo personalizado";
        product.Translations[0].SeoDescription =
            new string('a', 250);

        var metadata = PublicSeoMetadata.Product(product, "es");

        Assert.Equal("Titulo personalizado", metadata.Title);
        Assert.Equal(
            product.Translations[0].SeoDescription,
            metadata.Description);
    }

    [Fact]
    public void Product_BlankOverridesUseAutomaticMetadata()
    {
        var product = CreateProduct(
            "  Porcelanato   Calacatta  ",
            "  Acabado\n mate\t para pisos  ");

        product.Translations[0].SeoTitle = " ";
        product.Translations[0].SeoDescription = "\t";

        var metadata = PublicSeoMetadata.Product(product, "es");

        Assert.Equal(
            "Porcelanato Calacatta | REVESTIK",
            metadata.Title);

        Assert.Equal(
            "Acabado mate para pisos",
            metadata.Description);
    }

    [Fact]
    public void Product_PreservesIndependentCustomFields()
    {
        var product = CreateProduct("Calacatta", "Acabado mate");

        product.Translations[0].SeoTitle = "Titulo manual";

        var first = PublicSeoMetadata.Product(product, "es");

        Assert.Equal("Titulo manual", first.Title);
        Assert.Equal("Acabado mate", first.Description);

        product.Translations[0].SeoTitle = null;
        product.Translations[0].SeoDescription = "Descripcion manual";

        var second = PublicSeoMetadata.Product(product, "es");

        Assert.Equal("Calacatta | REVESTIK", second.Title);
        Assert.Equal("Descripcion manual", second.Description);
    }

    [Fact]
    public void Product_IncludesManufacturerWhenUseful()
    {
        var product = CreateProduct("Calacatta", "Acabado mate");

        product.Brand = "Fabricante";

        var metadata = PublicSeoMetadata.Product(product, "es");

        Assert.Equal(
            "Calacatta - Fabricante | REVESTIK",
            metadata.Title);
    }

    [Theory]
    [InlineData("Calacatta Fabricante", "Fabricante",
        "Calacatta Fabricante | REVESTIK")]
    [InlineData("Calacatta", "REVESTIK",
        "Calacatta | REVESTIK")]
    [InlineData("Calacatta | REVESTIK", null,
        "Calacatta | REVESTIK")]
    public void Product_DoesNotDuplicateBrand(
        string name, string? brand, string expected)
    {
        var product = CreateProduct(name, "Acabado mate");

        product.Brand = brand;

        var metadata = PublicSeoMetadata.Product(product, "es");

        Assert.Equal(expected, metadata.Title);
    }

    [Fact]
    public void Product_LimitsAutomaticMetadataSafely()
    {
        var product = CreateProduct(
            new string('a', 200),
            new string('b', 4000));

        var metadata = PublicSeoMetadata.Product(product, "es");

        Assert.InRange(metadata.Title.Length, 1, 180);
        Assert.EndsWith(" | REVESTIK", metadata.Title);

        Assert.NotNull(metadata.Description);
        Assert.InRange(metadata.Description.Length, 1, 160);
        Assert.EndsWith("\u2026", metadata.Description);
    }

    [Fact]
    public void Product_DoesNotSplitSurrogatePairs()
    {
        var description =
            new string('a', 158) + "\U0001F600" + "xyz";

        var product = CreateProduct("Calacatta", description);

        var metadata = PublicSeoMetadata.Product(product, "es");

        Assert.Equal(
            new string('a', 158) + "\u2026",
            metadata.Description);
    }

    [Fact]
    public void Product_AutomaticMetadataReflectsUpdatedContent()
    {
        var product = CreateProduct("Original", "Descripcion original");

        var before = PublicSeoMetadata.Product(product, "es");

        product.Translations[0].Name = "Actualizado";
        product.Translations[0].Description = "Descripcion actualizada";

        var after = PublicSeoMetadata.Product(product, "es");

        Assert.Equal("Original | REVESTIK", before.Title);
        Assert.Equal("Actualizado | REVESTIK", after.Title);

        Assert.Equal(
            "Descripcion actualizada",
            after.Description);

        Assert.Null(product.Translations[0].SeoTitle);
        Assert.Null(product.Translations[0].SeoDescription);
    }

    [Fact]
    public void Product_MissingTranslationDoesNotBecomeSeoEligible()
    {
        var product = CreateProduct("Calacatta", "Acabado mate");

        // The existing visitor-facing fallback is preserved.
        var metadata = PublicSeoMetadata.Product(product, "de");

        Assert.Equal("Calacatta | REVESTIK", metadata.Title);

        // But fallback content must not qualify as translated SEO.
        Assert.Equal(
            new[] { "es" },
            PublicSeoLanguages.ForProduct(product));
    }

    [Fact]
    public void Product_DoesNotInventMissingDescription()
    {
        var product = CreateProduct("Calacatta", null);

        var metadata = PublicSeoMetadata.Product(product, "es");

        Assert.Null(metadata.Description);
    }

    [Theory]
    [InlineData("es", "Producto no disponible | REVESTIK")]
    [InlineData("en", "Product unavailable | REVESTIK")]
    [InlineData("de", "Produkt nicht verfügbar | REVESTIK")]
    public void MissingProduct_PreservesLocalizedUnavailableTitle(
        string language, string expected)
    {
        var metadata = PublicSeoMetadata.Product(null, language);

        Assert.Equal(expected, metadata.Title);
        Assert.Null(metadata.Description);
    }

    [Theory]
    [InlineData("es", "Porcelanatos", "Acabados para pisos")]
    [InlineData("en", "Porcelain tiles", "Floor finishes")]
    [InlineData("de", "Feinsteinzeug", "Bodenbelaege")]
    public void Category_GeneratesLocalizedMetadata(
        string language,
        string expectedName,
        string expectedDescription)
    {
        var category = new CategoryDto
        {
            Slug = "porcelanatos",
            NameEs = "Porcelanatos",
            NameEn = "Porcelain tiles",
            NameDe = "Feinsteinzeug",
            DescriptionEs = "Acabados para pisos",
            DescriptionEn = "Floor finishes",
            DescriptionDe = "Bodenbelaege"
        };

        var metadata = PublicSeoMetadata.Category(
            category, language);

        Assert.Equal(
            expectedName + " | REVESTIK",
            metadata.Title);

        Assert.Equal(
            expectedDescription,
            metadata.Description);

        Assert.Equal(
            new[] { "es", "en", "de" },
            PublicSeoLanguages.ForCategory(category));
    }

    [Fact]
    public void Category_UsesActualHeroDescriptionWhenNeeded()
    {
        var category = new CategoryDto
        {
            NameEs = "Porcelanatos | REVESTIK",
            DescriptionEs = " ",
            HeroDescriptionEs =
                "  Acabados   para\n pisos  "
        };

        var metadata = PublicSeoMetadata.Category(
            category, "es");

        Assert.Equal(
            "Porcelanatos | REVESTIK",
            metadata.Title);

        Assert.Equal(
            "Acabados para pisos",
            metadata.Description);
    }

    [Fact]
    public void Category_BoundsAutomaticMetadata()
    {
        var category = new CategoryDto
        {
            NameEs = new string('a', 200),
            DescriptionEs = new string('b', 4000)
        };

        var metadata = PublicSeoMetadata.Category(
            category, "es");

        Assert.InRange(metadata.Title.Length, 1, 180);
        Assert.EndsWith(" | REVESTIK", metadata.Title);

        Assert.NotNull(metadata.Description);
        Assert.InRange(metadata.Description.Length, 1, 160);
        Assert.EndsWith("\u2026", metadata.Description);
    }

    [Fact]
    public void Category_IncompleteLanguageIsNotAdvertised()
    {
        const string origin = "https://revestikcr.com";

        var category = new CategoryDto
        {
            Slug = "porcelanatos",
            NameEs = "Porcelanatos",
            DescriptionEs = "Acabados para pisos",
            NameEn = "Porcelain tiles",
            DescriptionEn = "Floor finishes",
            NameDe = "Feinsteinzeug",
            DescriptionDe = null
        };

        var languages = PublicSeoLanguages.ForCategory(
            category);

        Assert.Equal(
            new[] { "es", "en" },
            languages);

        var english = PublicSeoUrls.ForVerifiedContent(
            origin + "/en/finishes/category/porcelanatos",
            origin,
            languages);

        Assert.NotNull(english);

        Assert.DoesNotContain(
            english.Alternates,
            item => item.Language == "de");

        Assert.Null(PublicSeoUrls.ForVerifiedContent(
            origin + "/de/oberflaechen/kategorie/porcelanatos",
            origin,
            languages));
    }

    [Fact]
    public void Product_CustomOverridesRemainLanguageSpecific()
    {
        var product = CreateProduct(
            "Porcelanato", "Acabado mate");

        product.Translations[0].SeoTitle =
            "Titulo personalizado";

        product.Translations.Add(new TranslationDto
        {
            LanguageCode = "en",
            Name = "Porcelain tile",
            Description = "Matte finish"
        });

        var spanish = PublicSeoMetadata.Product(
            product, "es");

        var english = PublicSeoMetadata.Product(
            product, "en");

        Assert.Equal(
            "Titulo personalizado",
            spanish.Title);

        Assert.Equal(
            "Porcelain tile | REVESTIK",
            english.Title);

        Assert.Equal(
            "Matte finish",
            english.Description);

        Assert.Null(product.Translations[1].SeoTitle);
    }

    private static ProductDto CreateProduct(
        string name,
        string? description,
        string language = "es") => new()
    {
        IsPublished = true,
        Slug = "calacatta",
        Translations =
        [
            new()
            {
                LanguageCode = language,
                Name = name,
                Description = description
            }
        ]
    };
}
