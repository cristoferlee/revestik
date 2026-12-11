using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Revestik.Public.Hosting;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoCommercialImagePolicyTests
{
    private const string Origin = PublicSeoIndexingConfiguration.ApprovedPublicOrigin;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ImageEligibility_FailsClosedOnUnverifiedOrRestrictedResponses(bool enabled)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Production", Args = []
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [PublicSeoIndexingConfiguration.EnabledKey] = enabled.ToString(),
            [PublicSeoIndexingConfiguration.BaseUrlKey] = Origin
        });
        builder.Services.AddRevestikPublicSite(builder.Configuration, builder.Environment);
        await using var app = builder.Build();
        app.UseRevestikPrelaunchNoIndex();

        // These test-only endpoints exercise the final response decision.
        // Actual API ownership and storage checks are covered separately.
        app.MapGet("/media/catalog/{id:int}", IResult (int id, HttpContext context) =>
        {
            if (id == 2)
                context.Response.Headers[PublicSeoPolicy.RobotsHeader] = PublicSeoPolicy.RestrictedDirective;
            if (id == 3)
                return Results.Text("Not an image");
            if (id == 4)
                return Results.File(Array.Empty<byte>(), "image/png");
            if (id == 5)
                return Results.File(new byte[] { 1 }, "image/svg+xml");
            if (id == 6)
                return Results.File(new byte[] { 1 }, "image/png", fileDownloadName: "image.png");
            return Results.File(new byte[] { 1 }, "image/png");
        }).AllowAnonymous();
        app.MapGet("/api/private/test-image", () => Results.File(new byte[] { 1 }, "image/png"))
            .AllowAnonymous();
        app.MapGet("/media/home-hero/{slot:int}", () => Results.File(new byte[] { 1 }, "image/png"));
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.BaseAddress = new Uri(Origin);

        using (var eligible = await client.GetAsync("/media/catalog/1"))
        {
            Assert.Equal(HttpStatusCode.OK, eligible.StatusCode);
            Assert.Equal(!enabled, eligible.Headers.Contains(PublicSeoPolicy.RobotsHeader));
        }
        using (var restricted = await client.GetAsync("/media/catalog/2"))
        {
            Assert.Equal(PublicSeoPolicy.RestrictedDirective,
                restricted.Headers.GetValues(PublicSeoPolicy.RobotsHeader).Single());
        }
        foreach (var path in new[]
        {
            "/media/catalog/3", "/media/catalog/4", "/media/catalog/5",
            "/media/catalog/6", "/media/catalog/01", "/media/catalog/1?edit=1",
            "/api/private/test-image", "/media/home-hero/1"
        })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("noindex", response.Headers.GetValues(PublicSeoPolicy.RobotsHeader).Single());
        }
    }
}
