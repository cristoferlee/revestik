using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoDynamicHostingTests(
    PublicSeoDynamicHostingTests.SeoHostFixture fixture)
    : IClassFixture<PublicSeoDynamicHostingTests.SeoHostFixture>
{
    private const string Origin = "https://revestikcr.com";

    [Theory]
    [InlineData("/es/acabados/tile", true, 1)]
    [InlineData("/es/nosotros", true, 0)]
    [InlineData("/en/about", true, 0)]
    [InlineData("/de/kontakt", true, 0)]
    [InlineData("/en/finishes/tile", true, 1)]
    [InlineData("/de/oberflaechen/tile", false, 1)]
    [InlineData("/es/acabados/missing", false, 1)]
    [InlineData("/es/acabados/unpublished", false, 1)]
    [InlineData("/en/finishes/missing", false, 1)]
    [InlineData("/de/oberflaechen/missing", false, 1)]
    [InlineData("/es/acabados/categoria/missing", false, 1)]
    [InlineData("/es/acabados/categoria/unavailable", false, 1)]
    [InlineData("/es/acabados/unavailable", false, 1)]
    [InlineData("/es/acabados/tile?edit=1", false, 1)]
    [InlineData("/es/acabados/categoria/pisos", true, 2)]
    [InlineData("/en/finishes/category/pisos?page=2", true, 2)]
    [InlineData("/de/oberflaechen/kategorie/pisos", false, 2)]
    [InlineData("/es/acabados?page=2", true, 3)]
    [InlineData("/es/acabados?page=99", false, 3)]
    [InlineData("/es/acabados?search=tile", false, 3)]
    [InlineData("/es/proyectos/hotel", true, 1)]
    [InlineData("/de/projekte/hotel", false, 1)]
    [InlineData("/es/proyectos?page=2", true, 1)]
    [InlineData("/es/proyectos?page=99", false, 1)]
    [InlineData("/es/acabados/categoria/pisos?page=99", false, 2)]
    [InlineData("/es/acabados?page=0", false, 3)]
    [InlineData("/es/acabados?search=no-match", false, 3)]
    [InlineData("/es/acabados?page=2&search=no-match", false, 3)]
    [InlineData("/es/acabados?search=offline", false, 2)]
    [InlineData("/es/proyectos?page=88", false, 1)]
    public async Task DynamicSeo_UsesResolvedContentOnly(
        string path, bool expectedCanonical, int expectedCalls)
    {
        var host = fixture.Dynamic;
        var callsBefore = host.Calls;
        var factory = host.Factory;

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(path);

        var html = await response.Content.ReadAsStringAsync();
        var calls = host.Calls - callsBefore;

        var expectedStatus =
            path.EndsWith("/missing", StringComparison.Ordinal) ||
            path.EndsWith("/unpublished", StringComparison.Ordinal) ||
            path.Contains("page=99", StringComparison.Ordinal) ||
            path.Contains("page=0", StringComparison.Ordinal) ||
            path.Contains("page=2&search=no-match", StringComparison.Ordinal)
                ? HttpStatusCode.NotFound
                : path.EndsWith("/unavailable", StringComparison.Ordinal) ||
                  path.Contains("search=offline", StringComparison.Ordinal) ||
                  path.Contains("page=88", StringComparison.Ordinal)
                    ? HttpStatusCode.ServiceUnavailable
                    : HttpStatusCode.OK;

        Assert.True(
            response.StatusCode == expectedStatus,
            $"SEO request: {path}\n" +
            $"HTTP status: {(int)response.StatusCode}\n" +
            $"Reader calls: {calls}\n" +
            $"Response body:\n{html}");

        var canonicals =
            System.Text.RegularExpressions.Regex.Matches(
                html, "rel=\"canonical\"");

        if (expectedCanonical)
        {
            Assert.Single(canonicals);

            Assert.Contains(
                $"rel=\"canonical\" href=\"{Origin}{path}\"",
                html);

            Assert.Contains("hreflang=\"es\"", html);
            Assert.Contains("hreflang=\"en\"", html);
            Assert.Contains("hreflang=\"x-default\"", html);

            if (path.Contains("/tile") ||
                path.Contains("/pisos") ||
                path.Contains("/hotel"))
            {
                Assert.DoesNotContain(
                    "hreflang=\"de\"", html);
            }
            else
            {
                Assert.Contains("hreflang=\"de\"", html);
            }
        }
        else
        {
            Assert.Empty(canonicals);

            // Match alternate links, not the footer language links.
            Assert.DoesNotContain(
                "rel=\"alternate\" hreflang=", html);
        }

        Assert.Single(
            System.Text.RegularExpressions.Regex.Matches(
                html, "name=\"robots\""));

        var structuredScripts =
            System.Text.RegularExpressions.Regex.Matches(
                html,
                "<script type=\"application/ld\\+json\">(.*?)</script>",
                System.Text.RegularExpressions.RegexOptions.Singleline);

        if (expectedCanonical)
        {
            var script = Assert.Single(structuredScripts);

            using var document =
                System.Text.Json.JsonDocument.Parse(
                    script.Groups[1].Value);

            Assert.Equal(
                "https://schema.org",
                document.RootElement
                    .GetProperty("@context").GetString());

            var graph = document.RootElement
                .GetProperty("@graph")
                .EnumerateArray()
                .ToArray();

            Assert.Contains(graph, node =>
                node.TryGetProperty("url", out var url) &&
                url.GetString() == Origin + path);

            if (path.EndsWith("/tile", StringComparison.Ordinal))
            {
                var productNode = Assert.Single(
                    graph, node =>
                        node.GetProperty("@type").GetString()
                            == "Product");

                Assert.False(
                    productNode.TryGetProperty("offers", out _));

                Assert.False(
                    productNode.TryGetProperty(
                        "aggregateRating", out _));

                Assert.Equal(
                    new[]
                    {
                        Origin + "/media/catalog/17",
                        Origin + "/media/catalog/20"
                    },
                    productNode.GetProperty("image")
                        .EnumerateArray()
                        .Select(i => i.GetString())
                        .ToArray());

                var english = path.StartsWith(
                    "/en/", StringComparison.Ordinal);

                AssertRenderedImage(
                    html,
                    "/media/catalog/17",
                    english
                        ? "Porcelain tile"
                        : "Detalle del porcelanato",
                    "eager");

                AssertRenderedImage(
                    html,
                    "/media/catalog/20",
                    english
                        ? "Matte finish"
                        : "Acabado mate",
                    "lazy");
            }

            if (path.EndsWith("/hotel", StringComparison.Ordinal))
            {
                var projectNode = Assert.Single(graph, node =>
                    node.GetProperty("@type").GetString()
                        == "CreativeWork");

                Assert.Equal(
                    new[]
                    {
                        Origin + "/api/public/projects/images/41",
                        Origin + "/api/public/projects/images/42"
                    },
                    projectNode.GetProperty("image")
                        .EnumerateArray()
                        .Select(i => i.GetString())
                        .ToArray());

                AssertRenderedImage(
                    html,
                    "/api/public/projects/images/41",
                    "Recepcion del hotel",
                    "eager");

                AssertRenderedImage(
                    html,
                    "/api/public/projects/images/42",
                    "Hotel",
                    "lazy");

                Assert.Contains(
                    $"property=\"og:image\" content=\"{Origin}/api/public/projects/images/41\"",
                    html);
            }

            if (path.Contains("/pisos", StringComparison.Ordinal))
            {
                var english = path.StartsWith(
                    "/en/", StringComparison.Ordinal);

                var hero = AssertRenderedImage(
                    html,
                    "/media/catalog/31",
                    english
                        ? "Flooring collection"
                        : "Coleccion de pisos");

                Assert.Contains("fetchpriority=\"high\"", hero);

                AssertRenderedImage(
                    html,
                    "/media/catalog/32",
                    english ? "Flooring" : "Pisos",
                    "lazy");

                Assert.Contains(
                    $"property=\"og:image\" content=\"{Origin}/media/catalog/31\"",
                    html);
            }

            foreach (var property in new[]
            {
                "og:type", "og:site_name", "og:title",
                "og:description", "og:url"
            })
            {
                Assert.Single(
                    System.Text.RegularExpressions.Regex.Matches(
                        html, $"property=\"{property}\""));
            }

            Assert.Contains(
                $"property=\"og:url\" content=\"{Origin}{path}\"",
                html);

            if (path.EndsWith("/tile", StringComparison.Ordinal))
            {
                Assert.Contains(
                    $"property=\"og:image\" content=\"{Origin}/media/catalog/17\"",
                    html);
            }
        }
        else
        {
            Assert.Empty(structuredScripts);
            Assert.DoesNotContain("property=\"og:url\"", html);
            Assert.DoesNotContain("property=\"og:title\"", html);
            Assert.DoesNotContain("property=\"og:image\"", html);
        }

        if (expectedStatus == HttpStatusCode.OK)
        {
            Assert.Equal("noindex",
                response.Headers.GetValues("X-Robots-Tag").Single());
        }
        else
        {
            Assert.Equal("noindex, nofollow",
                response.Headers.GetValues("X-Robots-Tag").Single());

            Assert.Contains(
                "name=\"robots\" content=\"noindex,nofollow\"",
                html);

            Assert.True(response.Headers.CacheControl?.NoStore);

            Assert.Equal(
                "text/html",
                response.Content.Headers.ContentType?.MediaType);

            Assert.Contains("<main", html);
        }

        Assert.Equal(expectedCalls, calls);
    }

    [Theory]
    [InlineData("/es/acabados?page=abc", 404)]
    [InlineData("/en/finishes?page=2&page=3", 404)]
    [InlineData("/de/projekte?page=99999999999", 404)]
    [InlineData("/es/acabados/categoria/pisos?page=abc", 404)]
    [InlineData("/es/proyectos?page=-1", 404)]
    [InlineData("/es/acabados?page=", 404)]
    [InlineData("/es/acabados?categoryId=abc", 400)]
    [InlineData("/en/finishes/category/pisos?subcategoryId=abc", 400)]
    public async Task MalformedListingQuery_DoesNotRequestContent(
        string path, int status)
    {
        var host = fixture.Malformed;
        var callsBefore = host.Calls;
        var root = host.Factory;

        using var client = root.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(path);
        var calls = host.Calls - callsBefore;

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(0, calls);

        Assert.True(response.Headers.CacheControl?.NoStore);

        Assert.Equal("noindex, nofollow",
            response.Headers.GetValues("X-Robots-Tag").Single());

        var html = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("rel=\"canonical\"", html);
        Assert.DoesNotContain("application/ld+json", html);
        Assert.DoesNotContain("property=\"og:url\"", html);
    }

    [Theory]
    [InlineData("/es/contacto", 0)]
    [InlineData("/es/acabados/tile", 1)]
    [InlineData("/en/finishes", 3)]
    public async Task AuthorizedEditor_DoesNotExposeSeoMetadata(
        string path, int expectedCalls)
    {
        var host = fixture.Editor;
        var callsBefore = host.Calls;
        var root = host.Factory;

        using var client = root.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var request = new HttpRequestMessage(
            HttpMethod.Get, path);

        request.Headers.Add(
            TestAuthenticationHandler.UserHeaderName,
            "admin-user");

        request.Headers.Add(
            TestAuthenticationHandler.RoleHeaderName,
            "Administrator");

        request.Headers.Add(
            "Cookie", "Revestik.Public.EditMode=1");

        using var response = await client.SendAsync(request);
        var calls = host.Calls - callsBefore;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedCalls, calls);

        Assert.True(response.Headers.CacheControl?.NoStore);

        Assert.Equal("noindex, nofollow",
            response.Headers.GetValues("X-Robots-Tag").Single());

        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("/css/public-inline-editor.css", html);

        Assert.Single(
            System.Text.RegularExpressions.Regex.Matches(
                html, "name=\"robots\""));

        Assert.Contains(
            "name=\"robots\" content=\"noindex,nofollow\"", html);

        Assert.DoesNotContain("rel=\"canonical\"", html);
        Assert.DoesNotContain("rel=\"alternate\" hreflang=", html);
        Assert.DoesNotContain("property=\"og:url\"", html);
        Assert.DoesNotContain("application/ld+json", html);
    }

    // xUnit v2 executes the cases in this class sequentially. Keep the three
    // scenarios on separate hosts, with a fresh client and a counter delta per case.
    public sealed class SeoHostFixture : IAsyncLifetime
    {
        internal SeoHost Dynamic { get; } = new();
        internal SeoHost Malformed { get; } = new();
        internal SeoHost Editor { get; } = new();

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            try
            {
                await Dynamic.DisposeAsync();
            }
            finally
            {
                try
                {
                    await Malformed.DisposeAsync();
                }
                finally
                {
                    await Editor.DisposeAsync();
                }
            }
        }
    }

    internal sealed class SeoHost
    {
        private readonly RevestikWebApplicationFactory root;
        private int calls;

        internal int Calls => Volatile.Read(ref calls);

        internal WebApplicationFactory<Program> Factory { get; }

        internal SeoHost()
        {
            root = new RevestikWebApplicationFactory(
                "Development",
                customizeTestServices: services =>
                {
                    services.AddHttpClient<PublicCatalogReader>()
                        .ConfigurePrimaryHttpMessageHandler(() =>
                            new SeoHandler(CountRequest));

                    services.AddHttpClient<FinishesHeroReader>()
                        .ConfigurePrimaryHttpMessageHandler(() =>
                            new SeoHandler(CountRequest));

                    services.AddHttpClient<PublicProjectsReader>()
                        .ConfigurePrimaryHttpMessageHandler(() =>
                            new SeoHandler(CountRequest));
                });

            Factory = root.WithWebHostBuilder(builder =>
                builder.ConfigureAppConfiguration((_, config) =>
                    config.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["PublicSite:BaseUrl"] = Origin
                        })));
        }

        private void CountRequest()
        {
            Interlocked.Increment(ref calls);
        }

        internal async Task DisposeAsync()
        {
            try
            {
                await Factory.DisposeAsync();
            }
            finally
            {
                await root.DisposeAsync();
            }
        }
    }

    private static string AssertRenderedImage(
        string html,
        string source,
        string expectedAlt,
        string? expectedLoading = null)
    {
        var pattern =
            @"<img\b[^>]*\ssrc=""" +
            System.Text.RegularExpressions.Regex.Escape(source) +
            @"""[^>]*>";

        var image = Assert.Single(
            System.Text.RegularExpressions.Regex.Matches(
                html,
                pattern,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            .Value;

        Assert.Contains(
            $"alt=\"{expectedAlt}\"",
            image);

        if (expectedLoading is not null)
        {
            Assert.Contains(
                $"loading=\"{expectedLoading}\"",
                image);
        }

        Assert.Matches(
            @"\bwidth=""[1-9][0-9]*""",
            image);

        Assert.Matches(
            @"\bheight=""[1-9][0-9]*""",
            image);

        return image;
    }

    private sealed class SeoHandler(Action onRequest)
        : HttpMessageHandler
    {
        private static ProductDto Product() => new()
        {
            Id = 1,
            Slug = "tile",
            IsPublished = true,
            Images =
            [
                new()
                {
                    Id = 17,
                    Role = "ProductCover",
                    DisplayOrder = 0,
                    AltEs = "Detalle del porcelanato",
                    AltEn = " "
                },
                new()
                {
                    Id = 20,
                    Role = "ProductGallery",
                    DisplayOrder = 1,
                    AltEs = "Acabado mate",
                    AltEn = "Matte finish"
                }
            ],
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
                }
            ]
        };

        private static CategoryDto Category() => new()
        {
            Id = 101,
            Slug = "pisos",
            NameEs = "Pisos",
            DescriptionEs = "Acabados para pisos",
            NameEn = "Flooring",
            DescriptionEn = "Floor finishes"
        };

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            onRequest();

            Assert.Equal(HttpMethod.Get, request.Method);

            var uri = request.RequestUri!;
            var query = QueryHelpers.ParseQuery(uri.Query);

            var page = query.TryGetValue("page", out var pageValue) &&
                int.TryParse(pageValue.ToString(), out var number)
                    ? number : 1;

            if (uri.AbsolutePath is
                "/api/public/catalog/products/missing" or
                "/api/public/catalog/products/unpublished" or
                "/api/public/catalog/categories/missing")
            {
                return Task.FromResult(
                    new HttpResponseMessage(
                        HttpStatusCode.NotFound));
            }

            if (uri.AbsolutePath is
                "/api/public/catalog/products/unavailable" or
                "/api/public/catalog/categories/unavailable")
            {
                return Task.FromResult(
                    new HttpResponseMessage(
                        HttpStatusCode.ServiceUnavailable));
            }

            var search = query.TryGetValue("search", out var searchValue)
                ? searchValue.ToString()
                : null;

            if ((uri.AbsolutePath == "/api/public/catalog/products" &&
                 search == "offline") ||
                (uri.AbsolutePath == "/api/public/projects" &&
                 page == 88))
            {
                return Task.FromResult(
                    new HttpResponseMessage(
                        HttpStatusCode.ServiceUnavailable));
            }

            object payload = uri.AbsolutePath switch
            {
                "/api/public/catalog/products/tile" =>
                    Product(),

                "/api/public/catalog/categories/pisos" =>
                    new CategoryDetailDto
                    {
                        Category = Category(),
                        Images =
                        [
                            new()
                            {
                                Id = 31,
                                Role = "CategoryHeroPrimary",
                                ContentType = "image/jpeg",
                                AltEs = "Coleccion de pisos",
                                AltEn = "Flooring collection"
                            },
                            new()
                            {
                                Id = 32,
                                Role = "CategoryGallery",
                                ContentType = "image/jpeg",
                                AltEs = " ",
                                AltEn = " "
                            }
                        ]
                    },

                "/api/public/catalog/categories" =>
                    new[] { Category() },

                "/api/public/catalog/products" =>
                    new ProductPageDto
                    {
                        Page = page,
                        PageSize = 12,
                        Total = search == "no-match" ? 0 : 13,
                        Items = page <= 2 && search != "no-match" ? [Product()] : []
                    },

                "/api/public/site/finishes-hero" =>
                    Array.Empty<HomeHeroSlideDto>(),

                "/api/public/projects/hotel" =>
                    new ProjectDetailDto
                    {
                        Id = 1,
                        Slug = "hotel",
                        TypeCode = "hospitality",
                        Name = "Hotel",
                        Description = "Published project",
                        SeoTitle = "Hotel | REVESTIK",
                        SeoDescription = "Published hotel",
                        AvailableLanguages = ["es", "en"],
                        Photos =
                        [
                            new()
                            {
                                Id = 41,
                                Role = "ProjectCover",
                                Width = 1200,
                                Height = 900,
                                Alt = "Recepcion del hotel"
                            },
                            new()
                            {
                                Id = 42,
                                Role = "ProjectGallery",
                                DisplayOrder = 1,
                                Width = 900,
                                Height = 1200,
                                Alt = " "
                            }
                        ]
                    },

                "/api/public/projects" =>
                    new ProjectPageDto
                    {
                        PageNumber = page,
                        PageSize = 12,
                        Total = 13,
                        Items = page <= 2
                            ? [new ProjectPreviewDto
                            {
                                Id = 1,
                                Slug = "hotel",
                                TypeCode = "hospitality",
                                Name = "Hotel",
                                CoverImageId = 1
                            }]
                            : []
                    },

                _ => throw new InvalidOperationException(
                    $"Unexpected SEO HTTP request: {uri}")
            };

            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(payload)
                });
        }
    }
}
