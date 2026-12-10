using System.Xml.Linq;
using Revestik.Public;
using System.Text.Json;
using Revestik.Api.Data;
using Revestik.Api.Models;
using Revestik.Api.Models.PublicCatalog;
using Revestik.Api.Models.PublicProjects;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Revestik.Public.Hosting;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoCommercialPolicyTests
{
    private const string Origin = PublicSeoIndexingConfiguration.ApprovedPublicOrigin;

    [Theory]
    [InlineData(false, true, 200, true, false, "/es/contacto", "noindex,follow")]
    [InlineData(true, true, 200, true, false, "/es/contacto", "index,follow")]
    [InlineData(true, false, 200, true, false, "/es/contacto", "noindex,nofollow")]
    [InlineData(true, true, 200, false, false, "/es/contacto", "noindex,follow")]
    [InlineData(true, true, 200, true, true, "/es/contacto", "noindex,nofollow")]
    [InlineData(true, true, 404, true, false, "/es/contacto", "noindex,nofollow")]
    [InlineData(true, true, 503, true, false, "/es/contacto", "noindex,nofollow")]
    [InlineData(true, true, 200, true, false, "/es/contacto?edit=1", "noindex,follow")]
    [InlineData(true, true, 200, true, false, "/es/contacto?authError=failed", "noindex,follow")]
    [InlineData(true, true, 200, true, false, "/es/contacto?utm_source=test", "index,follow")]
    [InlineData(true, true, 200, true, false, "/es/contacto?search=tile", "noindex,follow")]
    [InlineData(true, true, 200, true, false, "/es/contacto?unknown=1", "noindex,follow")]
    public void HtmlDecision_RequiresExplicitVerifiedContent(
        bool enabled, bool knownRoute, int status, bool verified, bool editing,
        string target, string expected)
    {
        var settings = Settings(enabled);
        var context = CreateContext(target);
        context.Response.StatusCode = status;

        Assert.Equal(expected, PublicSeoPolicy.ResolveHtmlDirective(
            settings, context, knownRoute, editing, status,
            verified ? Origin + "/es/contacto" : null));
    }

    [Theory]
    [InlineData("http", "revestikcr.com", "GET", false, null)]
    [InlineData("https", "localhost", "GET", false, null)]
    [InlineData("https", "revestikcr.com:8443", "GET", false, null)]
    [InlineData("https", "revestikcr.com", "POST", false, null)]
    [InlineData("https", "revestikcr.com", "GET", true, null)]
    [InlineData("https", "revestikcr.com", "GET", false, "noindex, nofollow")]
    [InlineData("https", "revestikcr.com", "GET", false, "noindex")]
    public void HtmlDecision_RejectsUnsafeRequestOrExistingRestriction(
        string scheme, string host, string method, bool authenticated, string? robots)
    {
        var context = CreateContext("/es/contacto");
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);
        context.Request.Method = method;
        if (authenticated)
            context.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "test-user")], "test"));
        if (robots is not null)
            context.Response.Headers[PublicSeoPolicy.RobotsHeader] = robots;

        Assert.NotEqual(PublicSeoPolicy.IndexableHtmlDirective,
            PublicSeoPolicy.ResolveHtmlDirective(Settings(true), context,
                true, false, 200, Origin + "/es/contacto"));
    }

    [Fact]
    public void HtmlDecision_DoesNotAcceptUnrelatedCanonical()
    {
        Assert.Equal("noindex,follow", PublicSeoPolicy.ResolveHtmlDirective(
            Settings(true), CreateContext("/es/contacto"), true, false, 200,
            Origin + "/es/nosotros"));
    }

    [Fact]
    public void HtmlDecision_RequiresAnActiveHttpContext()
    {
        Assert.Equal("noindex,nofollow", PublicSeoPolicy.ResolveHtmlDirective(
            Settings(true), null, true, false, null, Origin + "/es/contacto"));
    }

    [Theory]
    [InlineData("/es/proyectos/hotel", false, false)]
    [InlineData("/es/proyectos/hotel", true, true)]
    [InlineData("/de/projekte/hotel?edit=1", true, true)]
    [InlineData("/es/acabados/tile", false, true)]
    [InlineData("/es/acabados/tile", true, true)]
    [InlineData("/es/proyectos", false, true)]
    [InlineData("/es/proyectos", true, true)]
    [InlineData("/es/contacto", true, false)]
    [InlineData("/es/carrito", true, false)]
    public void HeadPlacement_PreservesPrelaunchAndResolvesCommercialProjectDetails(
        string path, bool enabled, bool expected)
    {
        Assert.Equal(expected,
            PublicSeoPolicy.UsesResolvedHead(Origin + path, Settings(enabled)));
    }

    private static PublicSeoIndexingConfiguration Settings(bool enabled)
    {
        using var configuration = new ConfigurationManager();
        configuration[PublicSeoIndexingConfiguration.BaseUrlKey] = Origin;
        configuration[PublicSeoIndexingConfiguration.EnabledKey] = enabled.ToString();
        return PublicSeoIndexingConfiguration.Resolve(configuration, isProduction: true);
    }

    private static DefaultHttpContext CreateContext(string target)
    {
        var uri = new Uri(Origin + target);
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString(uri.Host);
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = uri.AbsolutePath;
        context.Request.QueryString = new QueryString(uri.Query);
        return context;
    }
}

[Collection("Isolated production hosting tests")]
public sealed class PublicSeoCommercialHostingTests(
    PublicSeoCommercialHostingTests.CommercialHostFixture fixture)
    : IClassFixture<PublicSeoCommercialHostingTests.CommercialHostFixture>
{
    private const string Origin = PublicSeoIndexingConfiguration.ApprovedPublicOrigin;

    [Theory]
    [InlineData("/es", 200, true)]
    [InlineData("/en", 200, true)]
    [InlineData("/de", 200, true)]
    [InlineData("/es/contacto?utm_source=test", 200, true)]
    [InlineData("/en/contact", 200, true)]
    [InlineData("/de/kontakt", 200, true)]
    [InlineData("/es/nosotros", 200, true)]
    [InlineData("/es/soluciones", 200, true)]
    [InlineData("/es/acabados", 200, true)]
    [InlineData("/es/acabados?page=2", 200, true)]
    [InlineData("/es/acabados/categoria/pisos", 200, true)]
    [InlineData("/en/finishes/category/pisos?page=2", 200, true)]
    [InlineData("/de/oberflaechen/kategorie/pisos", 200, false)]
    [InlineData("/es/acabados/tile", 200, true)]
    [InlineData("/en/finishes/tile", 200, true)]
    [InlineData("/de/oberflaechen/tile", 200, false)]
    [InlineData("/es/acabados/unpublished", 404, false)]
    [InlineData("/es/acabados/unavailable", 503, false)]
    [InlineData("/es/acabados?page=99", 404, false)]
    [InlineData("/es/acabados?search=tile", 200, false)]
    [InlineData("/es/acabados?categoryId=101", 200, false)]
    [InlineData("/es/acabados/categoria/pisos?subcategoryId=2", 200, false)]
    [InlineData("/es/proyectos?page=2", 200, true)]
    [InlineData("/es/proyectos/hotel", 200, true)]
    [InlineData("/en/projects/hotel", 200, true)]
    [InlineData("/de/projekte/hotel", 200, false)]
    [InlineData("/es/contacto?edit=1", 200, false)]
    [InlineData("/es/contacto?authError=failed", 200, false)]
    [InlineData("/es/carrito", 200, false)]
    [InlineData("/es/privacidad", 200, false)]
    public async Task CommercialDocuments_HttpAndSingleMetaAgree(
        string path, int status, bool indexable)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal((HttpStatusCode)status, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var meta = Assert.Single(Regex.Matches(html,
            "name=\"robots\" content=\"([^\"]+)\""));
        if (indexable)
        {
            Assert.Equal(PublicSeoPolicy.IndexableHtmlDirective, meta.Groups[1].Value);
            Assert.False(response.Headers.Contains(PublicSeoPolicy.RobotsHeader));
        }
        else
        {
            Assert.StartsWith("noindex", meta.Groups[1].Value);
            Assert.Contains("noindex", response.Headers
                .GetValues(PublicSeoPolicy.RobotsHeader).Single());
        }
    }

    [Theory]
    [InlineData("/", 302)]
    [InlineData("/administracion", 200)]
    [InlineData("/api/health", 200)]
    [InlineData("/api/seo-commercial-unknown", 404)]
    [InlineData("/robots.txt", 200)]
    [InlineData("/sitemap.xml", 200)]
    [InlineData("/es/acabados?page=abc", 404)]
    public async Task NonEligibleResponses_KeepBlockingHeader(string path, int status)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal((HttpStatusCode)status, response.StatusCode);
        Assert.Contains("noindex", response.Headers
            .GetValues(PublicSeoPolicy.RobotsHeader).Single());
        if (path == "/robots.txt")
            Assert.Contains("Sitemap: " + Origin + "/sitemap.xml",
                await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/es/contacto?edit=1", "Administrator", true)]
    [InlineData("/es/acabados/tile?edit=1", "Administrator", true)]
    [InlineData("/es/contacto", "Sales", false)]
    public async Task AuthenticatedDocuments_RemainRestricted(
        string path, string role, bool editor)
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(TestAuthenticationHandler.UserHeaderName, "seo-test-user");
        request.Headers.Add(TestAuthenticationHandler.RoleHeaderName, role);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(PublicSeoPolicy.RestrictedDirective,
            response.Headers.GetValues(PublicSeoPolicy.RobotsHeader).Single());
        Assert.True(response.Headers.CacheControl?.NoStore);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Single(Regex.Matches(html, "name=\"robots\""));
        Assert.Contains("name=\"robots\" content=\"noindex,nofollow\"", html);
        if (editor)
            Assert.Contains("/css/public-inline-editor.css", html);
    }

    [Fact]
    public async Task OtherHost_IsNotIndexableDespiteValidCommercialSettings()
    {
        using var client = fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        using var response = await client.GetAsync("/es/contacto");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("noindex", response.Headers.GetValues(PublicSeoPolicy.RobotsHeader).Single());
        Assert.Contains("name=\"robots\" content=\"noindex,follow\"",
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RepeatedCacheableApiResponses_RemainNoIndex()
    {
        using var client = CreateClient();
        for (var i = 0; i < 2; i++)
        {
            using var response = await client.GetAsync("/api/public/site/home-hero");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("noindex", response.Headers.GetValues(PublicSeoPolicy.RobotsHeader).Single());
            await response.Content.ReadAsStringAsync();
        }
    }

    [Theory]
    [InlineData("/es/acabados/tile", "/es/acabados/tile", "/en/finishes/tile", "/media/catalog/17", "Product")]
    [InlineData("/en/finishes/tile", "/es/acabados/tile", "/en/finishes/tile", "/media/catalog/17", "Product")]
    [InlineData("/es/proyectos/hotel", "/es/proyectos/hotel", "/en/projects/hotel", "/api/public/projects/images/41", "CreativeWork")]
    [InlineData("/en/projects/hotel", "/es/proyectos/hotel", "/en/projects/hotel", "/api/public/projects/images/41", "CreativeWork")]
    public async Task ImageAndLanguageMetadata_AgreesWithIndexableDocument(
        string path, string spanish, string english, string image, string entityType)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains(PublicSeoPolicy.RobotsHeader));
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("name=\"robots\" content=\"index,follow\"", html);
        Assert.Single(Regex.Matches(html, "rel=\"canonical\""));
        Assert.Contains($"rel=\"canonical\" href=\"{Origin}{path}\"", html);
        Assert.Contains($"hreflang=\"es\" href=\"{Origin}{spanish}\"", html);
        Assert.Contains($"hreflang=\"en\" href=\"{Origin}{english}\"", html);
        Assert.Contains($"hreflang=\"x-default\" href=\"{Origin}{spanish}\"", html);
        Assert.DoesNotContain("rel=\"alternate\" hreflang=\"de\"", html);
        Assert.Contains($"property=\"og:url\" content=\"{Origin}{path}\"", html);
        Assert.Contains($"property=\"og:image\" content=\"{Origin}{image}\"", html);

        var script = Assert.Single(Regex.Matches(html,
            "<script type=\"application/ld\\+json\">(.*?)</script>", RegexOptions.Singleline));
        using var json = JsonDocument.Parse(script.Groups[1].Value);
        var entity = Assert.Single(json.RootElement.GetProperty("@graph").EnumerateArray(),
            node => node.GetProperty("@type").GetString() == entityType);
        Assert.Equal(Origin + path, entity.GetProperty("url").GetString());
        Assert.Equal(Origin + image, entity.GetProperty("image").GetString());
        Assert.False(entity.TryGetProperty("offers", out _));
        Assert.False(entity.TryGetProperty("aggregateRating", out _));

        // The existing XML builder must advertise exactly the same verified
        // localized URLs and image URL as the HTML and structured data.
        var sitemapXml = PublicSeoSitemap.Build(Origin,
            [new(spanish, ["es", "en"], [image])]);
        Assert.NotNull(sitemapXml);
        var xml = XDocument.Parse(sitemapXml);
        XNamespace sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
        XNamespace xhtml = "http://www.w3.org/1999/xhtml";
        XNamespace images = "http://www.google.com/schemas/sitemap-image/1.1";
        var urls = xml.Root!.Elements(sitemap + "url").ToArray();
        Assert.Equal(2, urls.Length);
        var entry = Assert.Single(urls,
            url => url.Element(sitemap + "loc")!.Value == Origin + path);
        Assert.Equal(Origin + image, entry.Element(images + "image")!.Element(images + "loc")!.Value);
        var alternates = entry.Elements(xhtml + "link").ToDictionary(
            link => (string)link.Attribute("hreflang")!, link => (string)link.Attribute("href")!);
        Assert.Equal(3, alternates.Count);
        Assert.Equal(Origin + spanish, alternates["es"]);
        Assert.Equal(Origin + english, alternates["en"]);
        Assert.Equal(Origin + spanish, alternates["x-default"]);
    }

    [Theory]
    [InlineData("/de/oberflaechen/tile")]
    [InlineData("/de/projekte/hotel")]
    [InlineData("/de/oberflaechen/kategorie/pisos")]
    public async Task FallbackContent_DoesNotAdvertiseCanonicalSocialOrStructuredMetadata(string path)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("noindex", response.Headers.GetValues(PublicSeoPolicy.RobotsHeader).Single());
        var html = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("rel=\"canonical\"", html);
        Assert.DoesNotContain("rel=\"alternate\" hreflang=", html);
        Assert.DoesNotContain("property=\"og:url\"", html);
        Assert.DoesNotContain("application/ld+json", html);
    }

    [Theory]
    [InlineData("/media/catalog/17", 200, true)]
    [InlineData("/media/catalog/017", 200, false)]
    [InlineData("/media/catalog/17?edit=1", 200, false)]
    [InlineData("/media/catalog/17?v=1", 200, false)]
    [InlineData("/media/catalog/18", 404, false)]
    [InlineData("/media/catalog/19", 503, false)]
    [InlineData("/media/catalog/20", 502, false)]
    [InlineData("/media/catalog/21", 502, false)]
    [InlineData("/media/catalog/0", 404, false)]
    [InlineData("/media/home-hero/1", 200, true)]
    [InlineData("/media/finishes-hero/1", 200, true)]
    [InlineData("/media/home-solutions", 200, true)]
    [InlineData("/media/home-hero/4", 404, false)]
    public async Task ProxyImages_RequireValidatedFileAndCanonicalPublicRoute(
        string path, int status, bool indexable)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal((HttpStatusCode)status, response.StatusCode);
        AssertImageRobots(response, indexable);
        if (status == 200)
            Assert.Equal(TestPng, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task ProxyImage_OnOtherHostOrAuthenticatedRequest_RemainsNoIndex()
    {
        using var other = fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        using var otherResponse = await other.GetAsync("/media/catalog/17");
        Assert.Equal(HttpStatusCode.OK, otherResponse.StatusCode);
        AssertImageRobots(otherResponse, false);

        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/media/catalog/17");
        request.Headers.Add(TestAuthenticationHandler.UserHeaderName, "seo-image-admin");
        request.Headers.Add(TestAuthenticationHandler.RoleHeaderName, "Administrator");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertImageRobots(response, false);
    }

    // The actual unified API routes read isolated test-host data and files.
    // No mocked result or SEO-specific SQL query grants visibility.
    [Fact]
    public async Task ApiImages_RespectPublicationAndKeepAdminMediaRestricted()
    {
        using var client = CreateClient();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RevestikDbContext>();
        var suffix = Guid.NewGuid().ToString("N");
        var category = new ProductCategory
        {
            Name = "SEO " + suffix, PublicSlug = "seo-" + suffix,
            PublicDescriptionEs = "Pisos publicados", CreatedAtUtc = DateTime.UtcNow
        };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();
        var subcategory = new ProductSubcategory
        {
            CategoryId = category.Id, Name = "SEO " + suffix,
            PublicSlug = "sub-" + suffix, CreatedAtUtc = DateTime.UtcNow
        };
        var product = new PublicCatalogProduct
        {
            Slug = "tile-" + suffix, IsPublished = true, CreatedAtUtc = DateTime.UtcNow
        };
        product.Translations.Add(new()
        {
            LanguageCode = "es", Name = "Porcelanato", Description = "Publicado"
        });
        db.ProductSubcategories.Add(subcategory);
        db.PublicCatalogProducts.Add(product);
        await db.SaveChangesAsync();
        db.PublicCatalogProductSubcategories.Add(new()
        {
            ProductId = product.Id, SubcategoryId = subcategory.Id
        });
        var catalog = new PublicCatalogImage
        {
            ProductId = product.Id, Role = "ProductCover", ContentType = "image/png",
            StorageKey = await WriteTestImageAsync(), Width = 1, Height = 1,
            FileSizeBytes = TestPng.Length, CreatedAtUtc = DateTime.UtcNow
        };
        var categoryImage = new PublicCatalogImage
        {
            CategoryId = category.Id, Role = "CategoryHeroPrimary", ContentType = "image/png",
            StorageKey = await WriteTestImageAsync(), Width = 1, Height = 1,
            FileSizeBytes = TestPng.Length, CreatedAtUtc = DateTime.UtcNow
        };
        db.Set<PublicCatalogImage>().AddRange(catalog, categoryImage);
        var project = new PublicProject
        {
            Slug = "project-" + suffix, TypeCode = "residential",
            IsPublished = true, CreatedAtUtc = DateTime.UtcNow
        };
        project.Translations.Add(new()
        {
            LanguageCode = "es", Name = "Proyecto", Description = "Publicado"
        });
        var projectImage = new PublicProjectImage
        {
            Role = "ProjectCover", ContentType = "image/png",
            StorageKey = await WriteTestImageAsync(), Width = 1, Height = 1,
            FileSizeBytes = TestPng.Length, CreatedAtUtc = DateTime.UtcNow
        };
        project.Images.Add(projectImage);
        db.Set<PublicProject>().Add(project);
        await db.SaveChangesAsync();

        var catalogPath = $"/api/public/catalog/images/{catalog.Id}";
        var projectPath = $"/api/public/projects/images/{projectImage.Id}";
        var categoryPath = $"/api/public/catalog/images/{categoryImage.Id}";
        foreach (var path in new[] { catalogPath, projectPath, categoryPath })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            AssertImageRobots(response, true);
            Assert.Equal(TestPng, await response.Content.ReadAsByteArrayAsync());
        }

        var privatePath = $"/api/admin/public-catalog/images/{catalog.Id}/content";
        using (var anonymous = await client.GetAsync(privatePath))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            AssertImageRobots(anonymous, false);
        }
        using (var request = new HttpRequestMessage(HttpMethod.Get, privatePath))
        {
            request.Headers.Add(TestAuthenticationHandler.UserHeaderName, "seo-private-admin");
            request.Headers.Add(TestAuthenticationHandler.RoleHeaderName, "Administrator");
            using var authorized = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);
            AssertImageRobots(authorized, false);
        }

        // Published metadata alone cannot make a missing active file indexable.
        File.Delete(Path.Combine(fixture.MediaRoot, "active", catalog.StorageKey));
        using (var missing = await client.GetAsync(catalogPath))
        {
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            AssertImageRobots(missing, false);
        }

        await File.WriteAllBytesAsync(Path.Combine(fixture.MediaRoot, "active", catalog.StorageKey), TestPng);
        product.IsPublished = false;
        project.IsPublished = false;
        await db.SaveChangesAsync();
        foreach (var path in new[] { catalogPath, projectPath, categoryPath })
        {
            using var hidden = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
            AssertImageRobots(hidden, false);
        }
    }

    [Fact]
    public async Task EditorialApiImages_AreIndexableOnlyAtPublicMediaRoutes()
    {
        using var client = CreateClient();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RevestikDbContext>();
        // The isolated production test host does not require a real SQL database.
        var home = new PublicHomeHeroSlide
        {
            Slot = 1, HeadingEs = "Home", DescriptionEs = "Imagen pública",
            ImageStorageKey = await WriteTestImageAsync(), ImageContentType = "image/png",
            UpdatedAtUtc = DateTime.UtcNow
        };
        var finishes = new PublicHomeHeroSlide
        {
            Slot = 4, HeadingEs = "Acabados", DescriptionEs = "Imagen pública",
            ImageStorageKey = await WriteTestImageAsync(), ImageContentType = "image/png",
            UpdatedAtUtc = DateTime.UtcNow
        };
        var homeSection = new PublicHomeSection
        {
            Key = "solutions", ContentEs = "{}", ImageStorageKey = await WriteTestImageAsync(),
            ImageContentType = "image/png", UpdatedAtUtc = DateTime.UtcNow
        };
        var solutions = new PublicSolutionsSection
        {
            Key = "hero", ContentEs = "{}", ImageStorageKey = await WriteTestImageAsync(),
            ImageContentType = "image/png", UpdatedAtUtc = DateTime.UtcNow
        };
        db.PublicHomeHeroSlides.AddRange(home, finishes);
        db.PublicHomeSections.Add(homeSection);
        db.PublicSolutionsSections.Add(solutions);
        await db.SaveChangesAsync();
        try
        {
            foreach (var path in new[]
            {
                "/api/public/site/home-hero/media/1",
                "/api/public/site/finishes-hero/media/1",
                "/api/public/site/home-sections/solutions/media",
                "/api/public/site/solutions-sections/hero/media",
                "/api/public/site/solutions-sections/hero/media?v=AAAAAAAAAAA%3D"
            })
            {
                using var response = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                AssertImageRobots(response, true);
                Assert.Equal(TestPng, await response.Content.ReadAsByteArrayAsync());
            }
            using var queryVariant = await client.GetAsync(
                "/api/public/site/solutions-sections/hero/media?edit=1");
            Assert.Equal(HttpStatusCode.OK, queryVariant.StatusCode);
            AssertImageRobots(queryVariant, false);

            using var adminRequest = new HttpRequestMessage(HttpMethod.Get,
                "/api/admin/public-site/solutions-sections/hero/media");
            adminRequest.Headers.Add(TestAuthenticationHandler.UserHeaderName, "seo-editorial-admin");
            adminRequest.Headers.Add(TestAuthenticationHandler.RoleHeaderName, "Administrator");
            using var admin = await client.SendAsync(adminRequest);
            Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
            AssertImageRobots(admin, false);
        }
        finally
        {
            db.PublicHomeHeroSlides.RemoveRange(home, finishes);
            db.PublicHomeSections.Remove(homeSection);
            db.PublicSolutionsSections.Remove(solutions);
            await db.SaveChangesAsync();
        }
    }

    private async Task<string> WriteTestImageAsync()
    {
        var key = Guid.NewGuid().ToString("N");
        var active = Path.Combine(fixture.MediaRoot, "active");
        Directory.CreateDirectory(active);
        await File.WriteAllBytesAsync(Path.Combine(active, key), TestPng);
        return key;
    }

    private static void AssertImageRobots(HttpResponseMessage response, bool indexable)
    {
        if (indexable)
            Assert.False(response.Headers.Contains(PublicSeoPolicy.RobotsHeader));
        else
            Assert.Contains("noindex", response.Headers.GetValues(PublicSeoPolicy.RobotsHeader).Single());
    }

    private static readonly byte[] TestPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jP1sAAAAASUVORK5CYII=");

    private HttpClient CreateClient() => fixture.Factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(Origin), AllowAutoRedirect = false,
            HandleCookies = false
        });

    public sealed class CommercialHostFixture : IAsyncLifetime
    {
        private readonly RevestikWebApplicationFactory root = new("Production",
            customizeTestServices: services =>
            {
                // This fixture exercises SSR and the HTTP policy, not SQL sitemap generation.
                // SEO-02C retains separate integration tests for the real source.
                services.AddSingleton<IPublicSeoSitemapSource>(new CommercialSitemapSource());
                services.AddHttpClient<PublicCatalogReader>()
                    .ConfigurePrimaryHttpMessageHandler(() => new CommercialContentHandler());
                services.AddHttpClient<FinishesHeroReader>()
                    .ConfigurePrimaryHttpMessageHandler(() => new CommercialContentHandler());
                services.AddHttpClient<PublicProjectsReader>()
                    .ConfigurePrimaryHttpMessageHandler(() => new CommercialContentHandler());
            });

        public WebApplicationFactory<Program> Factory { get; }
        public string MediaRoot => Path.Combine(root.PublicMediaTestRoot, "public-catalog");

        public CommercialHostFixture()
        {
            Factory = root.WithWebHostBuilder(builder =>
                builder.ConfigureAppConfiguration((_, config) =>
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        [PublicSeoIndexingConfiguration.BaseUrlKey] = Origin,
                        [PublicSeoIndexingConfiguration.EnabledKey] = "true",
                        ["PublicSite:LegalPagesEnabled"] = "true"
                    })));
        }

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            try { await Factory.DisposeAsync(); }
            finally { await root.DisposeAsync(); }
        }
    }

    private sealed class CommercialSitemapSource : IPublicSeoSitemapSource
    {
        public Task<string?> BuildAsync(string? configuredOrigin, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(PublicSeoSitemap.Build(configuredOrigin,
                [new("/es", ["es", "en", "de"])]));
        }
    }

    // Only anonymous published-content DTOs are served to the SSR readers.
    // The existing production host fixture uses isolated EF InMemory storage;
    // no SQL Server, Testcontainers, external network or production data is used.
    private sealed class CommercialContentHandler : HttpMessageHandler
    {
        private static ProductDto Product() => new()
        {
            Id = 1, Slug = "tile", IsPublished = true,
            Images = [new() { Id = 17, Role = "ProductCover" }],
            Translations =
            [
                new() { LanguageCode = "es", Name = "Porcelanato", Description = "Acabado mate" },
                new() { LanguageCode = "en", Name = "Porcelain tile", Description = "Matte finish" }
            ]
        };

        private static CategoryDto Category() => new()
        {
            Id = 101, Slug = "pisos", NameEs = "Pisos", DescriptionEs = "Acabados para pisos",
            NameEn = "Flooring", DescriptionEn = "Floor finishes"
        };

        private static ProjectDetailDto Project() => new()
        {
            Id = 1, Slug = "hotel", TypeCode = "hospitality", Name = "Hotel",
            Description = "Published project", SeoTitle = "Hotel | REVESTIK",
            SeoDescription = "Published hotel", AvailableLanguages = ["es", "en"],
            Photos = [new() { Id = 41, Role = "ProjectCover", Width = 1200, Height = 900 }]
        };

        private static HttpResponseMessage ImageResponse(byte[] bytes, string contentType)
        {
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            var uri = request.RequestUri!;
            var query = QueryHelpers.ParseQuery(uri.Query);
            var page = query.TryGetValue("page", out var value) &&
                int.TryParse(value.ToString(), out var number) ? number : 1;

            if (uri.AbsolutePath == "/api/public/catalog/products/unpublished")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            if (uri.AbsolutePath == "/api/public/catalog/products/unavailable")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

            // Isolate the proxy transport while preserving the real proxy
            // response validation in PublicSiteHostingExtensions.
            if (uri.AbsolutePath is "/api/public/catalog/images/17" or
                "/api/public/site/home-hero/media/1" or
                "/api/public/site/finishes-hero/media/1" or
                "/api/public/site/home-sections/solutions/media")
                return Task.FromResult(ImageResponse(TestPng, "image/png"));
            if (uri.AbsolutePath == "/api/public/catalog/images/18")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            if (uri.AbsolutePath == "/api/public/catalog/images/19")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            if (uri.AbsolutePath == "/api/public/catalog/images/20")
                return Task.FromResult(ImageResponse(TestPng, "text/plain"));
            if (uri.AbsolutePath == "/api/public/catalog/images/21")
                return Task.FromResult(ImageResponse([], "image/png"));

            object payload = uri.AbsolutePath switch
            {
                "/api/public/site/home-hero" or
                "/api/public/site/home-sections" or
                "/api/public/site/finishes-hero" or
                "/api/public/site/solutions-sections" or
                "/api/public/catalog/featured-products" or
                "/api/public/projects/featured" => Array.Empty<object>(),
                "/api/public/catalog/categories" => new[] { Category() },
                "/api/public/catalog/categories/pisos" => new CategoryDetailDto { Category = Category() },
                "/api/public/catalog/products/tile" => Product(),
                "/api/public/catalog/products" => new ProductPageDto
                {
                    Page = page, PageSize = 12, Total = 13,
                    Items = page <= 2 ? [Product()] : []
                },
                "/api/public/projects/hotel" => Project(),
                "/api/public/projects" => new ProjectPageDto
                {
                    PageNumber = page, PageSize = 12, Total = 13,
                    Items = page <= 2
                        ? [new ProjectPreviewDto { Id = 1, Slug = "hotel", TypeCode = "hospitality", Name = "Hotel", CoverImageId = 41 }]
                        : []
                },
                _ => throw new InvalidOperationException("Unexpected SEO reader request: " + uri)
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(payload)
            });
        }
    }
}
