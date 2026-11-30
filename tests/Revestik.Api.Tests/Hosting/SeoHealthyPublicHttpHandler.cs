using System.Net;
using System.Net.Http.Json;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

// Healthy, empty public content for tests concerned with navigation
// and editor authorization rather than upstream availability.
internal sealed class SeoHealthyPublicHttpHandler
    : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Assert.Equal(HttpMethod.Get, request.Method);

        object payload = request.RequestUri!.AbsolutePath switch
        {
            "/api/public/catalog/categories" =>
                Array.Empty<CategoryDto>(),

            "/api/public/catalog/products" =>
                new ProductPageDto
                {
                    Page = 1,
                    PageSize = 12,
                    Total = 0
                },

            "/api/public/site/finishes-hero" =>
                Array.Empty<HomeHeroSlideDto>(),

            "/api/public/projects" =>
                new ProjectPageDto
                {
                    PageNumber = 1,
                    PageSize = 12,
                    Total = 0
                },

            _ => throw new InvalidOperationException(
                "Unexpected public reader request: " +
                request.RequestUri)
        };

        return Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(payload)
            });
    }
}
