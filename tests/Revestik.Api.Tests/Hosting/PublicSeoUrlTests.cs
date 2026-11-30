using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Revestik.Public;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoUrlTests
{
    [Theory]
    [InlineData("/es", "/es", false)]
    [InlineData("/es/", "/es", false)]
    [InlineData("/en/about/", "/en/about", false)]
    [InlineData("/de/kontakt", "/de/kontakt", false)]
    [InlineData("/es/acabados/", "/es/acabados", false)]
    [InlineData("/es/acabados?page=1", "/es/acabados", false)]
    [InlineData("/es/acabados?page=2", "/es/acabados?page=2", true)]
    [InlineData("/en/finishes?page=3", "/en/finishes?page=3", true)]
    [InlineData("/de/projekte?page=2", "/de/projekte?page=2", true)]
    [InlineData("/es?utm_source=google", "/es", false)]
    [InlineData("/es?gclid=test", "/es", false)]
    [InlineData("/es?authError=test", "/es", false)]
    [InlineData("/es/acabados?page=2&utm_medium=cpc", "/es/acabados?page=2", true)]
    [InlineData("/es/acabados/porcelanato", "/es/acabados/porcelanato", true)]
    [InlineData("/en/projects/hotel", "/en/projects/hotel", true)]
    [InlineData("/de/oberflaechen/kategorie/fliesen?page=2",
        "/de/oberflaechen/kategorie/fliesen?page=2", true)]
    public void Normalize_ReturnsExpectedCandidate(
        string path,
        string expected,
        bool requiresVerification)
    {
        var result = PublicSeoUrls.Normalize(
            "https://localhost:7126" + path);

        Assert.NotNull(result);
        Assert.Equal(expected, result.Path);
        Assert.Equal(requiresVerification,
            result.RequiresContentVerification);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/administracion")]
    [InlineData("/api/health")]
    [InlineData("/es/carrito")]
    [InlineData("/en/cart")]
    [InlineData("/es/privacidad")]
    [InlineData("/es/unknown")]
    [InlineData("/es//acabados")]
    [InlineData("/es/acabados?edit=1")]
    [InlineData("/es/acabados?search=marmol")]
    [InlineData("/es/acabados?categoryId=10")]
    [InlineData("/es/acabados?subcategoryId=10")]
    [InlineData("/es/acabados?page=-1")]
    [InlineData("/es/acabados?page=0")]
    [InlineData("/es/acabados?page=abc")]
    [InlineData("/es/acabados?page=2&page=3")]
    [InlineData("/es/contacto?page=2")]
    [InlineData("/es/acabados?unknown=test")]
    [InlineData("/en/finishes/categoria/test")]
    public void Normalize_RejectsUnsupportedUrls(string path)
    {
        Assert.Null(PublicSeoUrls.Normalize(
            "https://localhost:7126" + path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("http://revestikcr.com")]
    [InlineData("https://localhost")]
    [InlineData("https://127.0.0.1")]
    [InlineData("https://revestikcr.com:7126")]
    [InlineData("https://user@revestikcr.com")]
    [InlineData("https://revestikcr.com/path")]
    [InlineData("https://revestikcr.com/?test=1")]
    [InlineData("https://revestikcr.com/#fragment")]
    public void InvalidOrigin_IsRejected(string? origin)
    {
        Assert.Null(PublicSeoUrls.ValidatedPublicOrigin(origin));
    }

    [Fact]
    public void Canonical_UsesConfiguredOriginNotRequestHost()
    {
        Assert.Equal(
            "https://revestikcr.com/es/contacto",
            PublicSeoUrls.EditorialCanonical(
                "https://untrusted.example/es/contacto?utm_source=test",
                "https://revestikcr.com/"));
    }

    [Theory]
    [InlineData("/es/acabados?page=2")]
    [InlineData("/es/acabados/porcelanato")]
    [InlineData("/es/acabados/categoria/pisos")]
    [InlineData("/es/proyectos/hotel")]
    public void DynamicCandidate_IsNotAdvertisedWithoutVerification(
        string path)
    {
        Assert.Null(PublicSeoUrls.EditorialCanonical(
            "https://localhost:7126" + path,
            "https://revestikcr.com"));
    }
}

public sealed class PublicSeoUrlHostingTests(
    PublicSeoUrlHostingTests.CanonicalHostFixture fixture)
    : IClassFixture<PublicSeoUrlHostingTests.CanonicalHostFixture>
{
    [Theory]
    [InlineData("/es/contacto?utm_source=test", "/es/contacto")]
    [InlineData("/en/contact?authError=test", "/en/contact")]
    [InlineData("/de/kontakt", "/de/kontakt")]
    public async Task EditorialPage_UsesNormalizedCanonical(
        string path, string expectedPath)
    {
        var factory = fixture.Factory;

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains(
            $"rel=\"canonical\" href=\"https://revestikcr.com{expectedPath}\"",
            html);

        Assert.Single(
            System.Text.RegularExpressions.Regex.Matches(
                html, "rel=\"canonical\""));

        Assert.Contains(
            "hreflang=\"x-default\" href=\"https://revestikcr.com/es/contacto\"",
            html);

        Assert.Contains(
            "name=\"robots\" content=\"noindex,follow\"",
            html);

        Assert.Equal("noindex",
            response.Headers.GetValues("X-Robots-Tag").Single());
    }

    public sealed class CanonicalHostFixture : IAsyncLifetime
    {
        private readonly RevestikWebApplicationFactory root = new("Development");
        public WebApplicationFactory<Program> Factory { get; }

        public CanonicalHostFixture()
        {
            Factory = root.WithWebHostBuilder(
                builder => builder.ConfigureAppConfiguration(
                    (_, config) => config.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["PublicSite:BaseUrl"] =
                                "https://revestikcr.com"
                        })));
        }

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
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
}


public sealed class PublicSeoPaginationTests
{
    [Theory]
    [InlineData(1, 1, 12, 0, 0, true)]
    [InlineData(1, 1, 12, 13, 12, true)]
    [InlineData(2, 2, 12, 13, 1, true)]
    [InlineData(2, 2, 12, 12, 0, false)]
    [InlineData(99, 99, 12, 13, 0, false)]
    [InlineData(10001, 10000, 12, 200000, 12, false)]
    [InlineData(0, 1, 12, 13, 12, false)]
    [InlineData(1, 1, 0, 13, 12, false)]
    [InlineData(1, 1, 12, 0, 1, false)]
    [InlineData(2, 2, 12, 13, 2, false)]
    public void PageEligibility_IsConservative(
        int requested, int returned, int size,
        int total, int count, bool expected)
    {
        Assert.Equal(expected,
            PublicSeoUrls.IsVerifiedPage(
                requested, returned, size, total, count));
    }
}
