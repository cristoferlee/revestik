using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Revestik.Api.Authorization;
using Revestik.Api.Tests.Hosting;

namespace Revestik.Api.Tests.Products;

public sealed class ProductAuthorizationTests(DevelopmentHttpHostFixture fixture)
    : IClassFixture<DevelopmentHttpHostFixture>, IAsyncLifetime
{
    private RevestikWebApplicationFactory factory => fixture.Factory;

    private HttpClient client = null!;

    public Task InitializeAsync()
    {
        client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost"),
                HandleCookies = true
            });

        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetProducts_WhenAnonymous_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/products");

        using var response = await client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetProducts_WithWarehouseRole_ReturnsOk()
    {
        using var request = CreateAuthenticatedRequest(
            RoleNames.Warehouse);

        using var response = await client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Administrator)]
    [InlineData(RoleNames.Accountant)]
    [InlineData(RoleNames.Sales)]
    public async Task GetProducts_WithAllowedRole_ReturnsOk(
        string role)
    {
        using var request = CreateAuthenticatedRequest(role);

        using var response = await client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/products")]
    [InlineData("PUT", "/api/products/1")]
    public async Task WriteProduct_WithWarehouseRole_ReturnsForbidden(
        string method,
        string path)
    {
        using var request = CreateAuthenticatedRequest(
            RoleNames.Warehouse,
            new HttpMethod(method),
            path);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Accountant)]
    [InlineData(RoleNames.Sales)]
    [InlineData(RoleNames.Warehouse)]
    public async Task DeleteProduct_WithoutAdministratorRole_ReturnsForbidden(
        string role)
    {
        using var request = CreateAuthenticatedRequest(
            role,
            HttpMethod.Delete,
            "/api/products/1");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Accountant)]
    [InlineData(RoleNames.Sales)]
    [InlineData(RoleNames.Warehouse)]
    public async Task ReactivateProduct_WithoutAdministratorRole_ReturnsForbidden(
        string role)
    {
        using var request = CreateAuthenticatedRequest(
            role,
            HttpMethod.Post,
            "/api/products/1/reactivate");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static HttpRequestMessage CreateAuthenticatedRequest(
        string role)
    {
        return CreateAuthenticatedRequest(
            role,
            HttpMethod.Get,
            "/api/products?page=1&pageSize=20");
    }

    private static HttpRequestMessage CreateAuthenticatedRequest(
        string role,
        HttpMethod method,
        string path)
    {
        var request = new HttpRequestMessage(
            method,
            path);

        request.Headers.Add(
            TestAuthenticationHandler.UserHeaderName,
            "product-authorization-test-user");

        request.Headers.TryAddWithoutValidation(
            TestAuthenticationHandler.RoleHeaderName,
            role);

        return request;
    }
}