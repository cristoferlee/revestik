using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Revestik.Api.Data;
using Revestik.Api.Models.PublicCatalog;
using Revestik.Api.Services.PublicCatalog;
using Revestik.Api.Services.PublicProjects;
using Revestik.Public;
using Revestik.Public.Hosting;
using Revestik.Public.Services;

namespace Revestik.Api.Services;

/// <summary>
/// On-demand sitemap generation from published content only.
/// Not invoked by the prelaunch discovery endpoints.
/// </summary>
public sealed class PublicSeoSitemapService(
    IServiceScopeFactory scopeFactory,
    IMemoryCache cache) : IPublicSeoSitemapSource, IDisposable
{
    private const int MaximumRowsPerSource = 5000;
    private const int MaximumContentEntries = 10000;

    private static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(2);
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object stateLock = new();
    private readonly object cacheKey = new();
    private long generation;
    private int activeMutations;

    private sealed record CachedSitemap(string Origin, string Xml);

    // Called around content mutations after authorization. Invalidate before
    // the write and suppress generation until every overlapping write finishes.
    // Even failed requests invalidate conservatively: a commit may have occurred
    // before an exception or cancellation prevented the success response.
    public IDisposable BeginContentMutation()
    {
        lock (stateLock)
        {
            generation++;
            activeMutations++;
            cache.Remove(cacheKey);
            return new MutationLease(this);
        }
    }

    private void EndContentMutation()
    {
        lock (stateLock)
            activeMutations--;
    }

    private sealed class MutationLease(PublicSeoSitemapService owner) : IDisposable
    {
        private PublicSeoSitemapService? service = owner;

        public void Dispose() =>
            Interlocked.Exchange(ref service, null)?.EndContentMutation();
    }

    // Access the cache only while holding stateLock; invalidation and insertion
    // must be atomic with respect to the generation counter.
    private string? ReadCached(string origin) =>
        cache.TryGetValue<CachedSitemap>(cacheKey, out var cached) &&
        cached is not null && cached.Origin == origin
            ? cached.Xml : null;

    public async Task<string?> BuildAsync(
        string? configuredOrigin,
        CancellationToken ct = default)
    {
        var origin = PublicSeoUrls.ValidatedPublicOrigin(configuredOrigin);
        if (origin is null)
            return null;

        ct.ThrowIfCancellationRequested();
        lock (stateLock)
        {
            if (activeMutations != 0)
                return null;

            if (ReadCached(origin) is { } cached)
                return cached;
        }

        await gate.WaitAsync(ct);
        try
        {
            long observedGeneration;
            lock (stateLock)
            {
                if (activeMutations != 0)
                    return null;

                if (ReadCached(origin) is { } cached)
                    return cached;

                observedGeneration = generation;
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<RevestikDbContext>();
            var entries = await ReadEntriesAsync(db, ct);
            var xml = PublicSeoSitemap.Build(origin, entries);

            ct.ThrowIfCancellationRequested();
            lock (stateLock)
            {
                // Discard an in-flight snapshot if a write started after the
                // reads began, even if that write has already completed.
                if (activeMutations != 0 || observedGeneration != generation)
                    return null;

                if (xml is not null)
                    cache.Set(cacheKey, new CachedSitemap(origin, xml), CacheLifetime);

                return xml;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public static async Task<IReadOnlyList<PublicSeoSitemapEntry>>
        ReadEntriesAsync(
            RevestikDbContext db,
            CancellationToken ct = default)
    {
        var categories = await PublicCatalogVisibility
            .VisibleCategories(db)
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Take(MaximumRowsPerSource + 1)
            .Select(c => new
            {
                Category = new CategoryDto
                {
                    Id = c.Id,
                    Slug = c.PublicSlug!,
                    NameEs = c.Name,
                    NameEn = c.PublicNameEn,
                    NameDe = c.PublicNameDe,
                    DescriptionEs = c.PublicDescriptionEs,
                    DescriptionEn = c.PublicDescriptionEn,
                    DescriptionDe = c.PublicDescriptionDe,
                    HeroTitleEs = c.PublicHeroTitleEs,
                    HeroTitleEn = c.PublicHeroTitleEn,
                    HeroTitleDe = c.PublicHeroTitleDe,
                    HeroDescriptionEs = c.PublicHeroDescriptionEs,
                    HeroDescriptionEn = c.PublicHeroDescriptionEn,
                    HeroDescriptionDe = c.PublicHeroDescriptionDe
                },

                ImageIds = db.Set<PublicCatalogImage>()
                    .Where(i => i.CategoryId == c.Id &&
                        (i.Role == "CategoryHeroPrimary" ||
                         i.Role == "CategoryGallery"))
                    .OrderBy(i =>
                        i.Role == "CategoryHeroPrimary" ? 0 : 1)
                    .ThenBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Id)
                    .Take(5)
                    .Select(i => i.Id)
                    .ToList()
            })
            .AsSingleQuery()
            .ToListAsync(ct);

        var products = await PublicCatalogVisibility
            .VisibleProducts(db)
            .AsNoTracking()
            .Where(p => db.Set<PublicCatalogImage>()
                .Any(i => i.ProductId == p.Id &&
                    i.Role == "ProductCover"))
            .OrderBy(p => p.Id)
            .Take(MaximumRowsPerSource + 1)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Slug = p.Slug,
                IsPublished = p.IsPublished,

                Images = db.Set<PublicCatalogImage>()
                    .Where(i => i.ProductId == p.Id &&
                        (i.Role == "ProductCover" ||
                         i.Role == "ProductGallery"))
                    .OrderBy(i =>
                        i.Role == "ProductCover" ? 0 : 1)
                    .ThenBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Id)
                    .Take(5)
                    .Select(i => new ImageDto
                    {
                        Id = i.Id
                    })
                    .ToList(),

                Translations = p.Translations
                    .Select(t => new TranslationDto
                    {
                        LanguageCode = t.LanguageCode,
                        Name = t.Name,
                        Description = t.Description
                    })
                    .ToList()
            })
            .AsSingleQuery()
            .ToListAsync(ct);

        var projects = await PublicProjectReader
            .VisibleProjects(db)
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Take(MaximumRowsPerSource + 1)
            .Select(p => new
            {
                p.Slug,

                ImageIds = p.Images
                    .Where(i =>
                        i.Role == "ProjectCover" ||
                        i.Role == "ProjectGallery")
                    .OrderBy(i =>
                        i.Role == "ProjectCover" ? 0 : 1)
                    .ThenBy(i => i.DisplayOrder)
                    .ThenBy(i => i.Id)
                    .Take(5)
                    .Select(i => i.Id)
                    .ToList(),

                Translations = p.Translations
                    .Select(t => new
                    {
                        t.LanguageCode,
                        t.Name,
                        t.Description
                    })
                    .ToList()
            })
            .AsSingleQuery()
            .ToListAsync(ct);

        if (categories.Count > MaximumRowsPerSource ||
            products.Count > MaximumRowsPerSource ||
            projects.Count > MaximumRowsPerSource ||
            categories.Count + products.Count + projects.Count >
                MaximumContentEntries)
        {
            // Never silently publish a truncated sitemap.
            throw new InvalidOperationException(
                "Public sitemap capacity exceeded.");
        }

        var entries = new List<PublicSeoSitemapEntry>();

        // The six established editorial landing pages.
        foreach (var page in Enumerable.Range(0, 6))
        {
            entries.Add(new(
                SiteLinks.Path("es", page),
                ["es", "en", "de"]));
        }

        foreach (var category in categories)
        {
            entries.Add(new(
                "/es/acabados/categoria/" + category.Category.Slug,
                PublicSeoLanguages.ForCategory(category.Category),
                ImagePaths("/media/catalog/", category.ImageIds)));
        }

        foreach (var product in products)
        {
            entries.Add(new(
                "/es/acabados/" + product.Slug,
                PublicSeoLanguages.ForProduct(product),
                ImagePaths(
                    "/media/catalog/",
                    product.Images.Select(i => i.Id))));
        }

        foreach (var project in projects)
        {
            var languages = PublicSeoLanguages.Normalize(
                project.Translations
                    .Where(t =>
                        !string.IsNullOrWhiteSpace(t.Name) &&
                        !string.IsNullOrWhiteSpace(t.Description))
                    .Select(t => t.LanguageCode));

            entries.Add(new(
                "/es/proyectos/" + project.Slug,
                languages,
                ImagePaths(
                    "/api/public/projects/images/",
                    project.ImageIds)));
        }

        return entries;
    }

    private static string[] ImagePaths(
        string prefix,
        IEnumerable<int> ids)
        => ids.Where(id => id > 0)
            .Distinct()
            .Take(5)
            .Select(id => prefix + id.ToString(
                System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();

    private int disposed;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
            return;

        cache.Remove(cacheKey);
        gate.Dispose();
    }
}
