using Revestik.Public;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicImageTextTests
{
    [Theory]
    [InlineData("es", "Detalle del porcelanato")]
    [InlineData("en", "Porcelain tile detail")]
    [InlineData("de", "Feinsteinzeug Detail")]
    public void Product_PreservesLocalizedAlt(
        string language, string expected)
    {
        var image = new ImageDto
        {
            AltEs = "Detalle del porcelanato",
            AltEn = "Porcelain tile detail",
            AltDe = "Feinsteinzeug Detail"
        };

        Assert.Equal(expected,
            PublicImageText.ForProduct(Product(), image, language));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Product_BlankAltUsesLocalizedName(string? alt)
    {
        var image = new ImageDto
        {
            AltEs = "Detalle del porcelanato",
            AltEn = alt
        };

        Assert.Equal(
            "Porcelain tile",
            PublicImageText.ForProduct(Product(), image, "en"));
    }

    [Fact]
    public void Product_MissingTranslationUsesExistingSpanishAlt()
    {
        var image = new ImageDto
        {
            AltEs = "Detalle del porcelanato"
        };

        Assert.Equal(
            "Detalle del porcelanato",
            PublicImageText.ForProduct(Product(), image, "de"));
    }

    [Fact]
    public void Product_ListWithoutImageMetadataUsesActualName()
    {
        Assert.Equal(
            "Porcelain tile",
            PublicImageText.ForProduct(Product(), null, "en"));
    }

    [Fact]
    public void Product_DoesNotInventMissingImageDescription()
    {
        Assert.Empty(PublicImageText.ForProduct(
            new ProductDto(), null, "es"));
    }

    [Fact]
    public void Category_UsesLocalizedDescriptionWhenAvailable()
    {
        var category = new CategoryDto
        {
            NameEs = "Porcelanatos",
            NameEn = "Porcelain tiles"
        };

        var image = new ImageDto
        {
            AltEn = "Porcelain tile collection"
        };

        Assert.Equal(
            "Porcelain tile collection",
            PublicImageText.ForCategory(category, image, "en"));
    }

    [Fact]
    public void Category_BlankAltUsesLocalizedCategoryName()
    {
        var category = new CategoryDto
        {
            NameEs = "Porcelanatos",
            NameDe = "Feinsteinzeug"
        };

        var image = new ImageDto
        {
            AltDe = " ",
            AltEs = "Coleccion de porcelanatos"
        };

        Assert.Equal(
            "Feinsteinzeug",
            PublicImageText.ForCategory(category, image, "de"));
    }

    [Theory]
    [InlineData("Recepcion del hotel", "Recepcion del hotel")]
    [InlineData(null, "Proyecto hotelero")]
    [InlineData("", "Proyecto hotelero")]
    [InlineData(" ", "Proyecto hotelero")]
    public void Project_PreservesDescriptionOrUsesName(
        string? alt, string expected)
    {
        Assert.Equal(
            expected,
            PublicImageText.ForProject(alt, "Proyecto hotelero"));
    }

    private static ProductDto Product() => new()
    {
        Slug = "porcelanato",
        Translations =
        [
            new()
            {
                LanguageCode = "es",
                Name = "Porcelanato"
            },
            new()
            {
                LanguageCode = "en",
                Name = "Porcelain tile"
            }
        ]
    };
}
