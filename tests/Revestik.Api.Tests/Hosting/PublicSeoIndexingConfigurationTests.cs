using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Revestik.Public.Hosting;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoIndexingConfigurationTests
{
    [Theory]
    [InlineData("Production", null, null, false)]
    [InlineData("Production", null, "https://revestikcr.com", false)]
    [InlineData("Production", "false", "https://revestikcr.com", false)]
    [InlineData("Production", "1", "https://revestikcr.com", false)]
    [InlineData("Production", "invalid", "https://revestikcr.com", false)]
    [InlineData("Production", "true", null, false)]
    [InlineData("Production", "true", "", false)]
    [InlineData("Production", "true", "http://revestikcr.com", false)]
    [InlineData("Production", "true", "https://localhost", false)]
    [InlineData("Production", "true", "https://127.0.0.1", false)]
    [InlineData("Production", "true", "https://revestikcr.com:8443", false)]
    [InlineData("Production", "true", "https://user@revestikcr.com", false)]
    [InlineData("Production", "true", "https://revestikcr.com/catalog", false)]
    [InlineData("Production", "true", "https://revestikcr.com/?page=1", false)]
    [InlineData("Production", "true", "https://revestikcr.com/#top", false)]
    [InlineData("Production", "true", "https://example.com", false)]
    [InlineData("Production", "true", "https://revestikcr.com.example.com", false)]
    [InlineData("Production", "true", "https://www.revestikcr.com", false)]
    [InlineData("Development", "true", "https://revestikcr.com", false)]
    [InlineData("Staging", "true", "https://revestikcr.com", false)]
    [InlineData("Testing", "true", "https://revestikcr.com", false)]
    [InlineData("Production", "true", "https://revestikcr.com", true)]
    [InlineData("Production", "TRUE", "https://REVESTIKCR.COM/", true)]
    public void Resolve_RequiresExplicitOptInAndApprovedProductionOrigin(
        string environmentName, string? enabled, string? origin, bool expected)
    {
        using var configuration = CreateConfiguration(enabled, origin);
        var environment = new TestEnvironment { EnvironmentName = environmentName };

        var settings = PublicSeoIndexingConfiguration.Resolve(
            configuration, environment.IsProduction());

        Assert.Equal(expected, settings.CanEnableCommercialIndexing);
    }

    [Fact]
    public void Resolve_NormalizesApprovedOriginWithoutEnablingIndexing()
    {
        using var configuration = CreateConfiguration(null, "https://REVESTIKCR.COM/");

        var settings = PublicSeoIndexingConfiguration.Resolve(configuration, true);

        Assert.Equal("https://revestikcr.com", settings.PublicOrigin);
        Assert.False(settings.CanEnableCommercialIndexing);
    }

    [Theory]
    [InlineData("Development", false)]
    [InlineData("Production", true)]
    public void SharedHostingRegistration_UsesOneImmutableConfigurationPerProvider(
        string environmentName, bool expected)
    {
        using var configuration = CreateConfiguration(null, "https://revestikcr.com");
        var environment = new TestEnvironment { EnvironmentName = environmentName };
        var services = new ServiceCollection();

        // Both executable hosts call this same registration method.
        // Resolve only the settings; do not start a host, HTTP client or database.
        services.AddRevestikPublicSite(configuration, environment);
        configuration[PublicSeoIndexingConfiguration.EnabledKey] = "true";
        using var provider = services.BuildServiceProvider();

        var first = provider.GetRequiredService<PublicSeoIndexingConfiguration>();
        Assert.Equal(expected, first.CanEnableCommercialIndexing);

        configuration[PublicSeoIndexingConfiguration.EnabledKey] = "false";
        var second = provider.GetRequiredService<PublicSeoIndexingConfiguration>();
        Assert.Same(first, second);
        Assert.Equal(expected, second.CanEnableCommercialIndexing);
    }

    private static ConfigurationManager CreateConfiguration(
        string? enabled, string? origin)
    {
        var configuration = new ConfigurationManager();
        if (enabled is not null)
            configuration[PublicSeoIndexingConfiguration.EnabledKey] = enabled;
        if (origin is not null)
            configuration[PublicSeoIndexingConfiguration.BaseUrlKey] = origin;
        return configuration;
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Revestik.Public";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
