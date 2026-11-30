using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Revestik.Public.Hosting;

namespace Revestik.Api.Tests.Hosting;

[Collection("Isolated production hosting tests")]
public sealed class PublicSeoPolicyProductionTests(
    ProductionHttpHostFixture fixture)
    : IClassFixture<ProductionHttpHostFixture>
{
    [Theory]
    [InlineData("/es/contacto")]
    [InlineData("/en/contact")]
    [InlineData("/de/kontakt")]
    [InlineData("/api/health")]
    public async Task SuccessfulResponses_AreNotIndexable(
        string path)
    {
        using var client = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            PublicSeoPolicy.PrelaunchDirective,
            response.Headers
                .GetValues(PublicSeoPolicy.RobotsHeader)
                .Single());
    }

    [Fact]
    public async Task RootRedirect_IsNotIndexable()
    {
        using var client = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            PublicSeoPolicy.PrelaunchDirective,
            response.Headers
                .GetValues(PublicSeoPolicy.RobotsHeader)
                .Single());
    }

    [Fact]
    public async Task UnknownApiRoute_RemainsNotFoundAndNoIndex()
    {
        using var client = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(
            "/api/seo-prelaunch-unknown");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            PublicSeoPolicy.PrelaunchDirective,
            response.Headers
                .GetValues(PublicSeoPolicy.RobotsHeader)
                .Single());
    }
}

public sealed class PublicSeoPolicyDevelopmentTests(
    DevelopmentHttpHostFixture fixture)
    : IClassFixture<DevelopmentHttpHostFixture>
{
    [Theory]
    [InlineData("/es/contacto")]
    [InlineData("/en/contact")]
    [InlineData("/de/kontakt")]
    public async Task DevelopmentPages_AreNotIndexable(
        string path)
    {
        using var client = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            PublicSeoPolicy.PrelaunchDirective,
            response.Headers
                .GetValues(PublicSeoPolicy.RobotsHeader)
                .Single());
    }

    [Fact]
    public async Task AdministratorEditor_RetainsRestrictedDirective()
    {
        using var client = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/es/contacto?edit=1");

        request.Headers.Add(
            TestAuthenticationHandler.UserHeaderName,
            "admin-user");

        request.Headers.Add(
            TestAuthenticationHandler.RoleHeaderName,
            "Administrator");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            PublicSeoPolicy.RestrictedDirective,
            response.Headers
                .GetValues(PublicSeoPolicy.RobotsHeader)
                .Single());

        Assert.Contains(
            "no-store",
            response.Headers.CacheControl?.ToString());

        Assert.Contains(
            "/css/public-inline-editor.css",
            await response.Content.ReadAsStringAsync());
    }
}


public sealed class PublicSeoPolicyHtmlTests(
    DevelopmentHttpHostFixture fixture)
    : IClassFixture<DevelopmentHttpHostFixture>
{
    [Theory]
    [InlineData(true, false, 200, "noindex,follow")]
    [InlineData(false, false, 200, "noindex,nofollow")]
    [InlineData(true, true, 200, "noindex,nofollow")]
    [InlineData(true, false, 404, "noindex,nofollow")]
    [InlineData(true, false, 503, "noindex,nofollow")]
    [InlineData(true, false, null, "noindex,nofollow")]
    public void HtmlDirective_IsFailClosed(
        bool knownRoute,
        bool editing,
        int? statusCode,
        string expected)
    {
        Assert.Equal(expected,
            PublicSeoPolicy.HtmlDirective(
                knownRoute, editing, statusCode));
    }

    [Theory]
    [InlineData("/es/contacto", "noindex,follow")]
    [InlineData("/en/contact", "noindex,follow")]
    [InlineData("/de/kontakt", "noindex,follow")]
    [InlineData("/es/carrito", "noindex,nofollow")]
    [InlineData("/en/cart", "noindex,nofollow")]
    [InlineData("/de/warenkorb", "noindex,nofollow")]
    [InlineData("/es/privacidad", "noindex,nofollow")]
    public async Task PublicDocument_HasExactlyOneRobotsDirective(
        string path,
        string expected)
    {
        using var client = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();

        Assert.Single(
            System.Text.RegularExpressions.Regex.Matches(
                html, "name=\"robots\""));

        Assert.Contains(
            $"name=\"robots\" content=\"{expected}\"",
            html);
    }

    [Fact]
    public async Task Editor_HasSingleRestrictedRobotsMeta()
    {
        using var client = fixture.Factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        using var request = new HttpRequestMessage(
            HttpMethod.Get, "/es/contacto?edit=1");

        request.Headers.Add(
            TestAuthenticationHandler.UserHeaderName,
            "admin-user");

        request.Headers.Add(
            TestAuthenticationHandler.RoleHeaderName,
            "Administrator");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();

        Assert.Single(
            System.Text.RegularExpressions.Regex.Matches(
                html, "name=\"robots\""));

        Assert.Contains(
            "name=\"robots\" content=\"noindex,nofollow\"",
            html);

        Assert.Equal("noindex, nofollow",
            response.Headers.GetValues("X-Robots-Tag").Single());

        Assert.Contains("no-store",
            response.Headers.CacheControl?.ToString());
    }
}
