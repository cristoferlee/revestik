using System.Net;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Revestik.Public;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoDiscoveryTests(PublicSeoDiscoveryTests.DiscoveryHostFixture fixture)
    : IClassFixture<PublicSeoDiscoveryTests.DiscoveryHostFixture>
{
    private const string Origin = "https://revestikcr.com";

    private static readonly XNamespace Sitemap =
        "http://www.sitemaps.org/schemas/sitemap/0.9";

    private static readonly XNamespace Xhtml =
        "http://www.w3.org/1999/xhtml";

    [Fact]
    public async Task Robots_IsPublicAndDoesNotAdvertiseSitemap()
    {
        var factory = fixture.Factory;

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response =
            await client.GetAsync("/robots.txt");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain",
            response.Content.Headers.ContentType?.MediaType);

        var content =
            await response.Content.ReadAsStringAsync();

        Assert.Contains("User-agent: *", content);
        Assert.Contains("Allow: /", content);
        Assert.Contains("Disallow: /administracion", content);
        Assert.Contains("Disallow: /api/", content);
        Assert.Contains(
            "Allow: /api/public/catalog/images/", content);
        Assert.Contains(
            "Allow: /api/public/projects/images/", content);

        Assert.DoesNotContain("Disallow: /es", content);
        Assert.DoesNotContain("Disallow: /en", content);
        Assert.DoesNotContain("Disallow: /de", content);
        Assert.DoesNotContain("Sitemap:", content);

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("/sitemap.xml")]
    [InlineData("/sitemap.xml?enabled=true")]
    public async Task Sitemap_RemainsUnavailableBeforeLaunch(
        string path)
    {
        var factory = fixture.Factory;

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound,
            response.StatusCode);

        Assert.True(response.Headers.CacheControl?.NoStore);

        Assert.Contains(
            "noindex",
            response.Headers.GetValues("X-Robots-Tag").Single());
    }

    [Fact]
    public void Xml_ImagesUseOnlyVerifiedLocalizedPages()
    {
        var xml = PublicSeoSitemap.Build(Origin,
        [
            new(
                "/es/acabados/tile",
                ["es", "en"],
                [
                    "/media/catalog/17",
                    "/media/catalog/20",
                    "/media/catalog/17"
                ])
        ]);

        Assert.NotNull(xml);

        var urls = XDocument.Parse(xml).Root!
            .Elements(Sitemap + "url")
            .ToArray();

        Assert.Equal(2, urls.Length);

        Assert.DoesNotContain(urls, url =>
            url.Element(Sitemap + "loc")!.Value
                .Contains("/de/"));

        foreach (var url in urls)
        {
            Assert.Equal(
                new[]
                {
                    Origin + "/media/catalog/17",
                    Origin + "/media/catalog/20"
                },
                ImageLocations(url));

            Assert.Equal(
                3, url.Elements(Xhtml + "link").Count());
        }
    }

    [Fact]
    public void Xml_RejectsInvalidAndUnrelatedImageRoutes()
    {
        var xml = PublicSeoSitemap.Build(Origin,
        [
            new(
                "/es/acabados/tile",
                ["es"],
                [
                    "/media/catalog/17",
                    "/media/catalog/0",
                    "/media/catalog/-1",
                    "/media/catalog/017",
                    "/media/catalog/17?v=1",
                    "/media/catalog/17#fragment",
                    "/media/catalog/%31",
                    "/api/public/projects/images/99",
                    "/administracion/images/1",
                    "https://external.example/image.jpg"
                ]),

            new(
                "/es/proyectos/hotel",
                ["es"],
                [
                    "/api/public/projects/images/21",
                    "/media/catalog/17"
                ]),

            new(
                "/es/acabados/categoria/pisos",
                ["es"],
                ["/media/catalog/31"]),

            new(
                "/es/carrito",
                ["es"],
                ["/media/catalog/77"]),

            new(
                "/es",
                ["es"],
                ["/media/catalog/17"])
        ]);

        Assert.NotNull(xml);

        var urls = XDocument.Parse(xml).Root!
            .Elements(Sitemap + "url")
            .ToDictionary(
                x => x.Element(Sitemap + "loc")!.Value);

        Assert.Equal(4, urls.Count);

        Assert.Equal(
            new[] { Origin + "/media/catalog/17" },
            ImageLocations(urls[Origin + "/es/acabados/tile"]));

        Assert.Equal(
            new[] { Origin + "/api/public/projects/images/21" },
            ImageLocations(urls[Origin + "/es/proyectos/hotel"]));

        Assert.Equal(
            new[] { Origin + "/media/catalog/31" },
            ImageLocations(urls[
                Origin + "/es/acabados/categoria/pisos"]));

        Assert.Empty(ImageLocations(urls[Origin + "/es"]));

        Assert.DoesNotContain("external.example", xml);
        Assert.DoesNotContain("/es/carrito", xml);
    }

    [Fact]
    public void Xml_DuplicateEntriesIntersectVerifiedImages()
    {
        var xml = PublicSeoSitemap.Build(Origin,
        [
            new(
                "/es/acabados/tile",
                ["es", "en"],
                [
                    "/media/catalog/17",
                    "/media/catalog/20"
                ]),

            new(
                "/es/acabados/tile",
                ["es"],
                [
                    "/media/catalog/20",
                    "/media/catalog/30"
                ])
        ]);

        Assert.NotNull(xml);

        var url = Assert.Single(
            XDocument.Parse(xml).Root!
                .Elements(Sitemap + "url"));

        Assert.Equal(
            new[] { Origin + "/media/catalog/20" },
            ImageLocations(url));

        Assert.Equal(
            Origin + "/es/acabados/tile",
            url.Element(Sitemap + "loc")!.Value);
    }

    [Fact]
    public void Xml_ImagesAreBoundedWithoutChangingOrder()
    {
        var paths = new[] { 17, 20, 19, 21, 22, 23 }
            .Select(id => "/media/catalog/" + id)
            .ToArray();

        var xml = PublicSeoSitemap.Build(Origin,
        [
            new("/es/acabados/tile", ["es"], paths)
        ]);

        Assert.NotNull(xml);

        var url = Assert.Single(
            XDocument.Parse(xml).Root!
                .Elements(Sitemap + "url"));

        Assert.Equal(
            paths.Take(5)
                .Select(path => Origin + path)
                .ToArray(),
            ImageLocations(url));
    }

    private static string[] ImageLocations(XElement url)
    {
        XNamespace ns =
            "http://www.google.com/schemas/sitemap-image/1.1";

        return url.Elements(ns + "image")
            .Select(image =>
                image.Element(ns + "loc")!.Value)
            .ToArray();
    }

    [Fact]
    public void Xml_UsesReciprocalVerifiedLanguages()
    {
        var xml = PublicSeoSitemap.Build(Origin,
        [
            new("/es/acabados/tile", ["es", "en"])
        ]);

        var root = XDocument.Parse(xml!).Root!;
        var urls = root.Elements(Sitemap + "url").ToArray();

        Assert.Equal(2, urls.Length);

        Assert.Equal(
            new[]
            {
                Origin + "/en/finishes/tile",
                Origin + "/es/acabados/tile"
            },
            urls.Select(url =>
                url.Element(Sitemap + "loc")!.Value));

        foreach (var url in urls)
        {
            var links = url.Elements(Xhtml + "link").ToArray();

            Assert.Equal(3, links.Length);

            Assert.Contains(links, link =>
                (string?)link.Attribute("hreflang") == "es" &&
                (string?)link.Attribute("href") ==
                    Origin + "/es/acabados/tile");

            Assert.Contains(links, link =>
                (string?)link.Attribute("hreflang") == "en" &&
                (string?)link.Attribute("href") ==
                    Origin + "/en/finishes/tile");

            Assert.Contains(links, link =>
                (string?)link.Attribute("hreflang") ==
                    "x-default" &&
                (string?)link.Attribute("href") ==
                    Origin + "/es/acabados/tile");

            Assert.DoesNotContain(links, link =>
                (string?)link.Attribute("hreflang") == "de");
        }
    }

    [Fact]
    public void Xml_RejectsNonCanonicalAndRestrictedPaths()
    {
        var xml = PublicSeoSitemap.Build(Origin,
        [
            new("/es", ["es"]),
            new("/es/carrito", ["es"]),
            new("/administracion", ["es"]),
            new("/es/acabados?search=tile", ["es"]),
            new("/es/acabados?edit=1", ["es"]),
            new("/es/acabados?page=2", ["es"]),
            new("/es/acabados/", ["es"]),
            new("/es/acabados/-invalid", ["es"]),
            new("/es/proyectos/hotel", ["en"]),
            new("/en/about", ["es", "en"]),
            new("/es/contacto#section", ["es"])
        ]);

        var root = XDocument.Parse(xml!).Root!;

        var url = Assert.Single(
            root.Elements(Sitemap + "url"));

        Assert.Equal(
            Origin + "/es",
            url.Element(Sitemap + "loc")!.Value);
    }

    [Fact]
    public void Xml_DuplicateEntriesAreConservative()
    {
        var xml = PublicSeoSitemap.Build(Origin,
        [
            new("/es/proyectos/hotel", ["es", "en", "de"]),
            new("/es/proyectos/hotel", ["es", "en"])
        ]);

        var root = XDocument.Parse(xml!).Root!;
        Assert.Equal(2, root.Elements(Sitemap + "url").Count());

        Assert.DoesNotContain("hreflang=\"de\"", xml!);
        Assert.DoesNotContain("<lastmod>", xml!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http://revestikcr.com")]
    [InlineData("https://localhost")]
    [InlineData("https://revestikcr.com/path")]
    public void Xml_InvalidOriginFailsClosed(string? origin)
    {
        Assert.Null(PublicSeoSitemap.Build(origin,
        [
            new("/es", ["es"])
        ]));
    }

    public sealed class DiscoveryHostFixture : IAsyncLifetime
    {
        public RevestikWebApplicationFactory Factory { get; } = CreateHost();

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync() => await Factory.DisposeAsync();
    }

    private static RevestikWebApplicationFactory CreateHost() =>
        new("Development", customizeTestServices: services =>
        {
            services.AddHttpClient<PublicCatalogReader>()
                .ConfigurePrimaryHttpMessageHandler(() =>
                    new RejectContentRequestHandler());

            services.AddHttpClient<PublicProjectsReader>()
                .ConfigurePrimaryHttpMessageHandler(() =>
                    new RejectContentRequestHandler());

            services.AddHttpClient<FinishesHeroReader>()
                .ConfigurePrimaryHttpMessageHandler(() =>
                    new RejectContentRequestHandler());
        });

    private sealed class RejectContentRequestHandler
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            throw new InvalidOperationException(
                "Discovery endpoints must not request content: " +
                request.RequestUri);
        }
    }
}
