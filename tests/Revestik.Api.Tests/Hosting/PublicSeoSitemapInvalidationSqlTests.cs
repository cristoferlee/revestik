using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Revestik.Api.Data;
using Revestik.Api.Services;
using Revestik.Api.Models;
using Revestik.Api.Models.PublicCatalog;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoSitemapInvalidationSqlTests(
    SqlServerIntegrationTestFixture fixture)
    : IClassFixture<SqlServerIntegrationTestFixture>
{
    private const string Origin = "https://revestikcr.com";

    [Fact]
    public async Task OverlappingWrites_DiscardInFlightGeneration_AndRefreshOnlyOnDemand()
    {
        await using var db = fixture.CreateDbContext();
        var category = new ProductCategory
        {
            Name = "Sitemap test category",
            PublicSlug = "sitemap-test-category",
            PublicDescriptionEs = "Test category",
            CreatedAtUtc = DateTime.UtcNow
        };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();
        var subcategory = new ProductSubcategory
        {
            CategoryId = category.Id,
            Name = "Sitemap test subcategory",
            PublicSlug = "sitemap-test-subcategory",
            CreatedAtUtc = DateTime.UtcNow
        };
        db.ProductSubcategories.Add(subcategory);
        await db.SaveChangesAsync();
        var live = new PublicCatalogProduct
        {
            Slug = "sitemap-test-product",
            IsPublished = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        live.Translations.Add(new()
        {
            LanguageCode = "es",
            Name = "Porcelanato",
            Description = "Acabado mate"
        });
        db.PublicCatalogProducts.Add(live);
        await db.SaveChangesAsync();
        db.PublicCatalogProductSubcategories.Add(new()
        {
            ProductId = live.Id,
            SubcategoryId = subcategory.Id
        });
        db.Set<PublicCatalogImage>().Add(new()
        {
            ProductId = live.Id,
            Role = "ProductCover",
            StorageKey = "sitemap-test-image",
            ContentType = "image/jpeg",
            Width = 600,
            Height = 400,
            FileSizeBytes = 512,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var connection = db.Database.GetConnectionString();
        Assert.False(string.IsNullOrWhiteSpace(connection));
        var counter = new BlockingReadCounter();

        var services = new ServiceCollection();
        services.AddMemoryCache();
        services.AddDbContext<RevestikDbContext>(options =>
            options.UseSqlServer(connection).AddInterceptors(counter));
        services.AddSingleton<PublicSeoSitemapService>();
        await using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<PublicSeoSitemapService>();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var building = service.BuildAsync(Origin, timeout.Token);
        try
        {
            await counter.Entered.Task.WaitAsync(timeout.Token);
            // Two writes overlap. Neither request may allow stale cache reuse.
            using var first = service.BeginContentMutation();
            using var second = service.BeginContentMutation();
            Assert.Null(await service.BuildAsync(Origin, timeout.Token));
            first.Dispose();
            Assert.Null(await service.BuildAsync(Origin, timeout.Token));
            second.Dispose();
            Assert.Equal(1, counter.Reads);
        }
        finally
        {
            counter.Release.TrySetResult();
            // Always observe the generation before disposing the scope/provider.
            await building;
        }

        // The write finished before the original query did; the epoch changed.
        Assert.Null(await building);
        Assert.Equal(3, counter.Reads);

        var refreshed = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => service.BuildAsync(Origin, timeout.Token)));
        Assert.NotNull(refreshed[0]);
        var productUrl = Origin + "/es/acabados/" + live.Slug;
        Assert.Contains(productUrl, refreshed[0]!);
        Assert.All(refreshed, xml => Assert.Equal(refreshed[0], xml));
        Assert.Equal(6, counter.Reads);
        Assert.Equal(refreshed[0], await service.BuildAsync(Origin, timeout.Token));
        Assert.Equal(6, counter.Reads);

        // A warm cache is also invalidated by a real unpublication. The
        // sitemap reader must not issue any SQL while the write is in progress.
        using (service.BeginContentMutation())
        {
            Assert.Null(await service.BuildAsync(Origin, timeout.Token));
            live.IsPublished = false;
            await db.SaveChangesAsync(timeout.Token);
            Assert.Equal(6, counter.Reads);
        }
        Assert.Equal(6, counter.Reads);
        var updated = await service.BuildAsync(Origin, timeout.Token);
        Assert.NotNull(updated);
        Assert.DoesNotContain(productUrl, updated!);
        Assert.Equal(9, counter.Reads);
    }

    private sealed class BlockingReadCounter : DbCommandInterceptor
    {
        private int reads;
        public int Reads => Volatile.Read(ref reads);
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref reads) == 1)
            {
                Entered.TrySetResult();
                await Release.Task.WaitAsync(cancellationToken);
            }
            return result;
        }
    }
}
