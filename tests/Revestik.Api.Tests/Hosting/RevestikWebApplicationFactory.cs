using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Revestik.Api.Data;
using Revestik.Api.Services.PublicCatalog;
using Revestik.Public.Services;

namespace Revestik.Api.Tests.Hosting;

public sealed class RevestikWebApplicationFactory(
    string environmentName,
    string? databaseConnectionString = null,
    string? projectFileStorageRoot = null,
    Action<IServiceCollection>? customizeTestServices = null)
    : WebApplicationFactory<Program>
{
    private readonly string inMemoryDatabaseName =
        $"RevestikHostingTests-{Guid.NewGuid()}";

    // Keep the InMemory store scoped to this factory, not the provider-wide
    // default root. Contexts and derived hosts of this factory share its data.
    private readonly InMemoryDatabaseRoot inMemoryDatabaseRoot = new();

    private readonly string productionStorageRoot = Path.Combine(
        Path.GetTempPath(),
        $"revestik-production-host-tests-{Guid.NewGuid():N}");

    // Unique per-host media storage. Test databases must never share App_Data with development.
    private readonly string publicMediaTestRoot = Path.Combine(
        Path.GetTempPath(),
        $"revestik-media-host-tests-{Guid.NewGuid():N}");

    public string PublicMediaTestRoot => publicMediaTestRoot;

    // Shared immutable test inputs, never production credentials or uploaded files.
    private static readonly Lazy<string> ProductionCertificateBase64 =
        new(CreateProductionCertificate);
    private static readonly Lazy<string> ProductionWebRoot =
        new(CreateProductionWebRoot);

    private string DefaultProjectFileStorageRoot => Path.Combine(
        Path.GetTempPath(), "revestik-test-files-" + inMemoryDatabaseName);

    private static string CreateProductionCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=Revestik-ProductionHostingTests",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(2));

        return Convert.ToBase64String(
            certificate.Export(X509ContentType.Pkcs12, "test-only-password"));
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        if (environmentName == "Production")
        {
            Directory.CreateDirectory(productionStorageRoot);

            // Minimal hosting consumes these settings before builder.Build().
            // DeferredHostBuilder forwards host configuration to the entry point.
            builder.ConfigureHostConfiguration(configuration =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RevestikStorage:RootPath"] = productionStorageRoot,
                    ["DataProtection:CertificateBase64"] = ProductionCertificateBase64.Value,
                    ["DataProtection:CertificatePassword"] = "test-only-password"
                }));
        }

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environmentName);

        // Use the appropriate static asset structure for the environment.
        builder.UseWebRoot(environmentName == "Production"
            ? ProductionWebRoot.Value
            : GetClientWebRoot());

        builder.UseSetting(
            "ConnectionStrings:RevestikDatabase",
            databaseConnectionString ??
            "Server=(local);Database=RevestikHostingTests;");

        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["RevestikStorage:RootPath"] =
                        environmentName == "Production"
                            ? productionStorageRoot
                            : null,

                    ["DataProtection:CertificateBase64"] =
                        environmentName == "Production"
                            ? ProductionCertificateBase64.Value
                            : null,

                    ["DataProtection:CertificatePassword"] =
                        environmentName == "Production"
                            ? "test-only-password"
                            : null,

                    ["ConnectionStrings:RevestikDatabase"] =
                        databaseConnectionString ??
                        "Server=(local);Database=RevestikHostingTests;",

                    ["AllowedOrigins:0"] =
                        "https://localhost:7081",

                    ["Authentication:ClientBaseUrl"] =
                        "https://localhost:7081",

                    ["ReloadStaticAssetsAtRuntime"] =
                        "false",

                    ["ProjectFileStorage:RootPath"] =
                        projectFileStorageRoot ?? DefaultProjectFileStorageRoot
                });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<RevestikDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<RevestikDbContext>>();
            services.RemoveAll<IDatabaseProvider>();
            services.RemoveAll<RevestikDbContext>();

            services.AddDbContext<RevestikDbContext>(options =>
            {
                if (databaseConnectionString is null)
                {
                    options.UseInMemoryDatabase(
                        inMemoryDatabaseName, inMemoryDatabaseRoot);
                }
                else
                {
                    options.UseSqlServer(databaseConnectionString);
                }
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // A test database does not contain the live media references. Prevent the
            // production cleanup worker from pruning any files during test startup.
            var cleanupRegistration = services.SingleOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IHostedService) &&
                descriptor.ImplementationType == typeof(PublicCatalogMediaCleanupWorker));
            if (cleanupRegistration is null)
                throw new InvalidOperationException("Expected the public media cleanup registration in the test host.");
            services.Remove(cleanupRegistration);

            // Even direct storage calls made by test endpoints must stay isolated.
            services.RemoveAll<PublicCatalogMediaStorage>();
            services.AddSingleton(new PublicCatalogMediaStorage(publicMediaTestRoot));

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    TestAuthenticationHandler.SchemeName;

                options.DefaultChallengeScheme =
                    TestAuthenticationHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions,
                TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName,
                    _ => { });

            // Test hosts are short-lived. Expire public reader handlers sooner
            // to reduce deferred retention by IHttpClientFactory. Production
            // registrations retain their normal lifetime; per-test overrides
            // can still specify a different lifetime when required.
            var publicReaderHandlerLifetime = TimeSpan.FromSeconds(1);
            services.AddHttpClient<PublicCatalogReader>()
                .SetHandlerLifetime(publicReaderHandlerLifetime);
            services.AddHttpClient<FinishesHeroReader>()
                .SetHandlerLifetime(publicReaderHandlerLifetime);
            services.AddHttpClient<PublicProjectsReader>()
                .SetHandlerLifetime(publicReaderHandlerLifetime);

            customizeTestServices?.Invoke(services);
        });
    }

    private static string GetClientWebRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null &&
               !File.Exists(
                   Path.Combine(directory.FullName, "Revestik.sln")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException(
                "The repository root could not be located.");
        }

        return Path.Combine(
            directory.FullName,
            "src",
            "Revestik.Client",
            "wwwroot");
    }

    private static string CreateProductionWebRoot()
    {
        var source = GetClientWebRoot();

        // Reproduce the published /administracion/ layout once per test process.
        // Only static assets are shared. No test should write to this snapshot.
        var testRoot = Path.Combine(
            Path.GetTempPath(),
            "revestik-hosting-" + Guid.NewGuid().ToString("N"));

        try
        {
            var destination = Path.Combine(testRoot, "administracion");
            Directory.CreateDirectory(destination);

            foreach (var file in Directory.EnumerateFiles(
                         source, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(source, file);
                var target = Path.Combine(destination, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
        }
        catch
        {
            DeleteOwnedDirectory(testRoot);
            throw;
        }

        // A factory may be disposed while another factory still serves assets.
        // Keep the shared snapshot until this test process exits normally.
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            DeleteOwnedDirectory(testRoot);

        return testRoot;
    }

    public override async ValueTask DisposeAsync()
    {
        // The base implementation stops the host and disposes derived factories.
        // Synchronous Dispose() also reaches this override through the base class.
        await base.DisposeAsync().ConfigureAwait(false);

        DeleteOwnedDirectory(publicMediaTestRoot);
        DeleteOwnedDirectory(productionStorageRoot);

        // Caller-provided directories are not owned by this factory.
        if (projectFileStorageRoot is null)
            DeleteOwnedDirectory(DefaultProjectFileStorageRoot);
    }

    private static void DeleteOwnedDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Test directory cleanup failed: {path}: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"Test directory cleanup failed: {path}: {ex.Message}");
        }
    }
}
