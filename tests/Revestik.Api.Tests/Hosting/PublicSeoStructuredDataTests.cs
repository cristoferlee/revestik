using System.Text.Json;
using Revestik.Public;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoStructuredDataTests
{
    private const string Origin = "https://revestikcr.com";

    [Fact]
    public void Home_DescribesVerifiedOrganizationAndWebsite()
    {
        var json = PublicSeoStructuredData.Build(
            Origin + "/es", "REVESTIK", "Acabados en Costa Rica");

        Assert.NotNull(json);

        using var document = JsonDocument.Parse(json);

        var graph = document.RootElement
            .GetProperty("@graph").EnumerateArray().ToArray();

        var organization = Assert.Single(graph, node =>
            node.GetProperty("@type").GetString()
                == "Organization");

        Assert.Equal("REVESTIK",
            organization.GetProperty("name").GetString());

        Assert.Equal("revestikcr@gmail.com",
            organization.GetProperty("email").GetString());

        Assert.Equal("+50661682122",
            organization.GetProperty("telephone").GetString());

        var address = organization.GetProperty("address");

        Assert.Equal("Parrita",
            address.GetProperty("addressLocality").GetString());

        Assert.Equal("CR",
            address.GetProperty("addressCountry").GetString());

        Assert.Contains(graph, node =>
            node.GetProperty("@type").GetString() == "WebSite");
    }

    [Fact]
    public void Product_UsesActualContentWithoutInventingOffers()
    {
        var product = Product();

        var json = PublicSeoStructuredData.Build(
            Origin + "/es/acabados/tile",
            "Porcelanato | REVESTIK",
            "Acabado mate",
            "/media/catalog/17",
            product);

        Assert.NotNull(json);

        using var document = JsonDocument.Parse(json);

        var node = Assert.Single(
            document.RootElement
                .GetProperty("@graph")
                .EnumerateArray(),
            item => item.GetProperty("@type").GetString()
                == "Product");

        Assert.Equal("Porcelanato",
            node.GetProperty("name").GetString());

        Assert.Equal("Acabado mate",
            node.GetProperty("description").GetString());

        Assert.Equal("Marca de prueba",
            node.GetProperty("brand")
                .GetProperty("name").GetString());

        Assert.False(node.TryGetProperty("offers", out _));
        Assert.False(node.TryGetProperty("review", out _));
        Assert.False(node.TryGetProperty("aggregateRating", out _));
        Assert.False(node.TryGetProperty("availability", out _));
    }

    [Fact]
    public void InlineJson_EscapesScriptBreakingContent()
    {
        var dangerous =
            "</script><script>alert(1)</script>";

        var json = PublicSeoStructuredData.Build(
            Origin + "/es",
            dangerous,
            "Descripción & contenido");

        Assert.NotNull(json);

        Assert.DoesNotContain("<", json);
        Assert.DoesNotContain("</script>", json);

        using var document = JsonDocument.Parse(json);

        var page = Assert.Single(
            document.RootElement
                .GetProperty("@graph")
                .EnumerateArray(),
            item => item.GetProperty("@type").GetString()
                == "WebPage");

        Assert.Equal(dangerous,
            page.GetProperty("name").GetString());
    }

    [Fact]
    public void InvalidAndUnpublishedContentFailsClosed()
    {
        var product = Product();
        product.IsPublished = false;

        Assert.Null(PublicSeoStructuredData.Build(
            Origin + "/es/acabados/tile",
            "Porcelanato", "Acabado mate",
            product: product));

        Assert.Null(PublicSeoStructuredData.Build(
            Origin + "/de/oberflaechen/tile",
            "Fliese", "Beschreibung",
            product: Product()));

        Assert.Null(PublicSeoStructuredData.Build(
            "http://localhost/es",
            "REVESTIK", "Acabados"));

        Assert.Null(PublicSeoStructuredData.Build(
            Origin + "/es/carrito",
            "Carrito", "Productos"));
    }

    [Fact]
    public void Product_GalleryIsOrderedAndDeduplicated()
    {
        var product = Product();

        product.Images =
        [
            new() { Id = 30, Role = "ProductGallery", DisplayOrder = 2 },
            new() { Id = 17, Role = "ProductCover", DisplayOrder = 0 },
            new() { Id = 20, Role = "ProductGallery", DisplayOrder = 1 },
            new() { Id = 20, Role = "ProductGallery", DisplayOrder = 1 },
            new() { Id = 0, Role = "ProductGallery", DisplayOrder = 3 },
            new() { Id = 99, Role = "Unknown", DisplayOrder = 4 }
        ];

        var json = PublicSeoStructuredData.Build(
            Origin + "/es/acabados/tile",
            "Porcelanato | REVESTIK",
            "Acabado mate",
            "/media/catalog/17",
            product);

        var entity = ReadNode(json, "Product");

        Assert.Equal(
            new[]
            {
                Origin + "/media/catalog/17",
                Origin + "/media/catalog/20",
                Origin + "/media/catalog/30"
            },
            entity.GetProperty("image")
                .EnumerateArray()
                .Select(x => x.GetString())
                .ToArray());

        // The page continues to use its primary image.
        var page = ReadNode(json, "WebPage");

        Assert.Equal(
            Origin + "/media/catalog/17",
            page.GetProperty("image").GetString());
    }

    [Fact]
    public void Product_SingleImagePreservesExistingContract()
    {
        var product = Product();

        product.Images =
        [
            new() { Id = 17, Role = "ProductCover" }
        ];

        var json = PublicSeoStructuredData.Build(
            Origin + "/es/acabados/tile",
            "Porcelanato",
            "Acabado mate",
            "/media/catalog/17",
            product);

        var entity = ReadNode(json, "Product");

        Assert.Equal(
            JsonValueKind.String,
            entity.GetProperty("image").ValueKind);

        Assert.Equal(
            Origin + "/media/catalog/17",
            entity.GetProperty("image").GetString());
    }

    [Fact]
    public void Product_DoesNotInventMissingGalleryImages()
    {
        var product = Product();

        product.Images =
        [
            new() { Id = -1, Role = "ProductCover" },
            new() { Id = 99, Role = "Unknown" }
        ];

        var json = PublicSeoStructuredData.Build(
            Origin + "/es/acabados/tile",
            "Porcelanato",
            "Acabado mate",
            product: product);

        var entity = ReadNode(json, "Product");

        Assert.False(entity.TryGetProperty("image", out _));
    }

    [Fact]
    public void Project_GalleryUsesCanonicalUrlsAndFiveImageLimit()
    {
        var project = new ProjectDetailDto
        {
            Slug = "hotel",
            Name = "Proyecto hotelero",
            Description = "Acabados interiores",
            AvailableLanguages = ["es"],
            Photos =
            [
                new() { Id = 15, Role = "ProjectGallery", DisplayOrder = 5 },
                new() { Id = 10, Role = "ProjectCover" },
                new() { Id = 12, Role = "ProjectGallery", DisplayOrder = 2 },
                new() { Id = 11, Role = "ProjectGallery", DisplayOrder = 1 },
                new() { Id = 13, Role = "ProjectGallery", DisplayOrder = 3 },
                new() { Id = 14, Role = "ProjectGallery", DisplayOrder = 4 },
                new() { Id = 11, Role = "ProjectGallery", DisplayOrder = 1 },
                new() { Id = 99, Role = "Unknown" }
            ]
        };

        var json = PublicSeoStructuredData.Build(
            Origin + "/es/proyectos/hotel",
            "Proyecto hotelero",
            "Acabados interiores",
            "/api/public/projects/images/10",
            project: project);

        var entity = ReadNode(json, "CreativeWork");

        Assert.Equal(
            Enumerable.Range(10, 5)
                .Select(id =>
                    Origin + "/api/public/projects/images/" + id)
                .ToArray(),
            entity.GetProperty("image")
                .EnumerateArray()
                .Select(x => x.GetString())
                .ToArray());
    }

    private static JsonElement ReadNode(
        string? json, string type)
    {
        Assert.NotNull(json);

        using var document = JsonDocument.Parse(json);

        return Assert.Single(
            document.RootElement
                .GetProperty("@graph")
                .EnumerateArray(),
            item => item.GetProperty("@type").GetString() == type)
            .Clone();
    }

    private static ProductDto Product() => new()
    {
        Slug = "tile",
        IsPublished = true,
        Brand = "Marca de prueba",
        Price = 12000,
        Currency = "CRC",
        Translations =
        [
            new()
            {
                LanguageCode = "es",
                Name = "Porcelanato",
                Description = "Acabado mate"
            }
        ]
    };
}
