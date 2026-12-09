using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Revestik.Api.Tests.Hosting;

[Collection("Isolated production hosting tests")]
public sealed class PublicLegalPublicationTests(
    ProductionHttpHostFixture fixture)
    : IClassFixture<ProductionHttpHostFixture>
{
    private static readonly (string Path, string Heading)[] Documents =
    [
        ("/es/aviso-legal", "Aviso legal"),
        ("/es/privacidad", "Política de privacidad"),
        ("/es/cookies-y-almacenamiento", "Cookies y almacenamiento local"),
        ("/es/terminos-de-uso", "Términos de uso")
    ];

    private static WebApplicationFactoryClientOptions ClientOptions =>
        new()
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        };

    [Fact]
    public async Task Production_Default_KeepsLegalDocumentsClosed()
    {
        using var client = fixture.Factory.CreateClient(ClientOptions);

        using var page = await client.GetAsync("/es/contacto");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        var html = await page.Content.ReadAsStringAsync();

        foreach (var document in Documents)
        {
            Assert.DoesNotContain(
                $"href=\"{document.Path}\"", html);

            using var response = await client.GetAsync(document.Path);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    [Fact]
    public async Task Production_Enabled_PublishesOnlyLegalDocuments()
    {
        await using var enabledFactory =
            fixture.Factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["PublicSite:LegalPagesEnabled"] = "true"
                        }));
            });

        using var client = enabledFactory.CreateClient(ClientOptions);

        foreach (var route in new[]
                 {
                     "/es/contacto",
                     "/en/contact",
                     "/de/kontakt"
                 })
        {
            using var page = await client.GetAsync(route);

            Assert.Equal(HttpStatusCode.OK, page.StatusCode);

            var html = await page.Content.ReadAsStringAsync();

            foreach (var document in Documents)
                Assert.Contains($"href=\"{document.Path}\"", html);
        }

        foreach (var document in Documents)
        {
            using var response = await client.GetAsync(document.Path);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var html = WebUtility.HtmlDecode(
                await response.Content.ReadAsStringAsync());

            Assert.Contains($"<h1>{document.Heading}</h1>", html);

            Assert.Contains(
                "name=\"robots\" content=\"noindex,nofollow\"",
                html);

            Assert.Contains(
                "noindex",
                response.Headers.GetValues("X-Robots-Tag").Single());
        }

        using var registration =
            await client.GetAsync("/es/crear-cuenta");

        Assert.Equal(HttpStatusCode.NotFound, registration.StatusCode);
    }
}
