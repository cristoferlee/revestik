using System.Net;
using System.Xml.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Revestik.Public;
using Revestik.Api.Services;
using Revestik.Public.Hosting;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoCommercialDiscoveryTests
{
    private const string Origin = "https://revestikcr.com";

    [Theory]
    [InlineData("Development", "true", Origin, Origin, true)]
    [InlineData("Production", null, Origin, Origin, true)]
    [InlineData("Production", "false", Origin, Origin, true)]
    [InlineData("Production", "invalid", Origin, Origin, true)]
    [InlineData("Production", "true", null, Origin, true)]
    [InlineData("Production", "true", "https://other.example", Origin, true)]
    [InlineData("Production", "true", Origin, "https://other.example", true)]
    [InlineData("Production", "true", Origin, "https://revestikcr.com:444", true)]
    [InlineData("Production", "true", Origin, "http://revestikcr.com", true)]
    [InlineData("Production", "true", Origin, Origin, false)]
    public async Task ClosedDiscovery_DoesNotResolveOrQuerySource(
        string environment, string? enabled, string? origin, string address,
        bool registerSource)
    {
        var source = new CountingSource();
        var resolutions = 0;
        await using var app = await StartAsync(environment, enabled, origin,
            registerSource ? () =>
            {
                Interlocked.Increment(ref resolutions);
                return source;
            } : null);
        using var client = app.GetTestClient();
        client.BaseAddress = new Uri(address);

        using var robots = await client.GetAsync("/robots.txt");
        Assert.Equal(HttpStatusCode.OK, robots.StatusCode);
        Assert.Equal(PublicSeoDiscovery.PrelaunchRobots,
            await robots.Content.ReadAsStringAsync());
        Assert.True(robots.Headers.CacheControl?.NoStore);

        foreach (var path in new[] { "/sitemap.xml", "/sitemap.xml?enabled=true" })
        {
            using var sitemap = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, sitemap.StatusCode);
            Assert.True(sitemap.Headers.CacheControl?.NoStore);
            Assert.Equal("noindex", sitemap.Headers.GetValues("X-Robots-Tag").Single());
        }

        Assert.Equal(0, resolutions);
        Assert.Equal(0, source.Calls);
    }

    [Fact]
    public async Task CommercialRobots_AdvertisesOnlyConfiguredOrigin_WithoutResolvingSource()
    {
        var resolutions = 0;
        await using var app = await StartAsync("Production", "true", Origin, () =>
        {
            Interlocked.Increment(ref resolutions);
            return new CountingSource();
        });
        using var client = app.GetTestClient();
        client.BaseAddress = new Uri(Origin);

        using var robots = await client.GetAsync("/robots.txt");
        Assert.Equal(HttpStatusCode.OK, robots.StatusCode);
        Assert.Equal("text/plain", robots.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PublicSeoDiscovery.PrelaunchRobots +
            "Allow: /api/public/site/home-hero/media/\n" +
            "Allow: /api/public/site/finishes-hero/media/\n" +
            "Allow: /api/public/site/home-sections/solutions/media\n" +
            "Allow: /api/public/site/solutions-sections/hero/media\n" +
            "\nSitemap: " + Origin + "/sitemap.xml\n",
            await robots.Content.ReadAsStringAsync());
        Assert.True(robots.Headers.CacheControl?.NoStore);
        Assert.Equal(0, resolutions);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task CommercialSitemap_ReturnsCompleteXmlOrTemporaryFailure(
        bool unavailable, bool throws)
    {
        var source = new CountingSource(unavailable, throws);
        await using var app = await StartAsync("Production", "true", Origin, () => source);
        using var client = app.GetTestClient();
        client.BaseAddress = new Uri(Origin);

        using var response = await client.GetAsync("/sitemap.xml");
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("noindex", response.Headers.GetValues("X-Robots-Tag").Single());
        Assert.Equal(1, source.Calls);
        Assert.Equal(Origin, source.LastOrigin);

        var body = await response.Content.ReadAsStringAsync();
        if (unavailable || throws)
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Equal("60", response.Headers.GetValues("Retry-After").Single());
            Assert.DoesNotContain("test-only internal error", body);
            Assert.DoesNotContain("<urlset", body);
        }
        else
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/xml", response.Content.Headers.ContentType?.MediaType);
            XNamespace sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
            var locations = XDocument.Parse(body).Descendants(sitemap + "loc")
                .Select(x => x.Value).ToArray();
            Assert.Equal(2, locations.Length);
            Assert.Contains(Origin + "/es", locations);
            Assert.Contains(Origin + "/en", locations);
        }
    }

    // Exercise the real shared discovery mapping and middleware without EF,
    // production secrets, the full API host, or a listening network socket.
    private static async Task<WebApplication> StartAsync(
        string environment, string? enabled, string? origin,
        Func<IPublicSeoSitemapSource>? source)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environment,
            Args = []
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [PublicSeoIndexingConfiguration.EnabledKey] = enabled,
            [PublicSeoIndexingConfiguration.BaseUrlKey] = origin
        });
        builder.Services.AddRevestikPublicSite(builder.Configuration, builder.Environment);
        if (source is not null)
            builder.Services.AddSingleton<IPublicSeoSitemapSource>(_ => source());

        var app = builder.Build();
        app.UseRevestikPrelaunchNoIndex();
        app.MapRevestikSeoDiscovery();
        try
        {
            await app.StartAsync();
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    private sealed class CountingSource(bool unavailable = false, bool throws = false)
        : IPublicSeoSitemapSource
    {
        public int Calls { get; private set; }
        public string? LastOrigin { get; private set; }

        public Task<string?> BuildAsync(string? configuredOrigin, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            Calls++;
            LastOrigin = configuredOrigin;
            if (throws)
                throw new InvalidOperationException("test-only internal error");
            return Task.FromResult(unavailable ? null : PublicSeoSitemap.Build(
                configuredOrigin, [new("/es", ["es", "en"])]));
        }
    }
}

// The real unified host must register the optional source as the same cache
// singleton used by content invalidation. Its public liveness remains separate.
[Collection("Isolated production hosting tests")]
public sealed class PublicSeoCommercialDiscoveryApiTests(ProductionHttpHostFixture fixture)
    : IClassFixture<ProductionHttpHostFixture>
{
    [Fact]
    public async Task UnifiedHost_RegistersOneSitemapSource_AndAdvertisesItOnlyWhenEnabled()
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [PublicSeoIndexingConfiguration.EnabledKey] = "true",
                    [PublicSeoIndexingConfiguration.BaseUrlKey] = "https://revestikcr.com"
                })));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://revestikcr.com"),
            AllowAutoRedirect = false
        });
        Assert.Same(factory.Services.GetRequiredService<PublicSeoSitemapService>(),
            factory.Services.GetRequiredService<IPublicSeoSitemapSource>());

        using var robots = await client.GetAsync("/robots.txt");
        Assert.Equal(HttpStatusCode.OK, robots.StatusCode);
        Assert.Contains("Sitemap: https://revestikcr.com/sitemap.xml",
            await robots.Content.ReadAsStringAsync());

        using var health = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal("noindex", health.Headers.GetValues("X-Robots-Tag").Single());
        Assert.True(health.Headers.CacheControl?.NoStore);
    }
}
