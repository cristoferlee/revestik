using System.Xml.Linq;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Revestik.Api.Data;
using Revestik.Api.Models;
using Revestik.Api.Models.PublicCatalog;
using Revestik.Api.Models.PublicProjects;
using Revestik.Api.Services;
using Revestik.Public;

namespace Revestik.Api.Tests.Hosting;

public sealed class PublicSeoSitemapSqlTests(
    SqlServerIntegrationTestFixture fixture)
    : IClassFixture<SqlServerIntegrationTestFixture>
{
    private const string Origin = "https://revestikcr.com";

    private static string Unique(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}";

    [Fact]
    public async Task Sitemap_UsesPublishedCatalogAndVerifiedTranslations()
    {
        await using var db = fixture.CreateDbContext();

        var category = new ProductCategory
        {
            Name = Unique("Pisos"),
            PublicSlug = Unique("category"),
            PublicNameEn = "Flooring",
            PublicDescriptionEs = "Acabados para pisos",
            PublicDescriptionEn = "Floor finishes",
            IsActive = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();

        var subcategory = new ProductSubcategory
        {
            CategoryId = category.Id,
            Name = Unique("Porcelanato"),
            PublicSlug = Unique("subcategory"),
            CreatedAtUtc = DateTime.UtcNow
        };

        db.ProductSubcategories.Add(subcategory);
        await db.SaveChangesAsync();

        var live = Product(published: true);
        var hidden = Product(published: false);
        var archived = Product(published: false);
        archived.IsArchived = true;
        var noCover = Product(published: true);

        db.PublicCatalogProducts.AddRange(
            live, hidden, archived, noCover);

        await db.SaveChangesAsync();

        foreach (var product in new[]
        {
            live, hidden, archived, noCover
        })
        {
            db.PublicCatalogProductSubcategories.Add(new()
            {
                ProductId = product.Id,
                SubcategoryId = subcategory.Id
            });
        }

        var covers = new List<PublicCatalogImage>();

        foreach (var product in new[]
        {
            live, hidden, archived
        })
        {
            var cover = new PublicCatalogImage
            {
                ProductId = product.Id,
                Role = "ProductCover",
                StorageKey = Unique("image"),
                ContentType = "image/jpeg",
                Width = 600,
                Height = 400,
                FileSizeBytes = 512,
                CreatedAtUtc = DateTime.UtcNow
            };

            covers.Add(cover);
            db.Set<PublicCatalogImage>().Add(cover);
        }

        var gallery = CatalogImage("ProductGallery");
        gallery.ProductId = live.Id;

        var categoryHero = CatalogImage("CategoryHeroPrimary");
        categoryHero.CategoryId = category.Id;

        var categoryGallery = CatalogImage("CategoryGallery");
        categoryGallery.CategoryId = category.Id;

        var orphanGallery = CatalogImage("ProductGallery");
        orphanGallery.ProductId = noCover.Id;

        db.Set<PublicCatalogImage>().AddRange(
            gallery,
            categoryHero,
            categoryGallery,
            orphanGallery);

        await db.SaveChangesAsync();

        var liveImages = new[]
        {
            Origin + "/media/catalog/" + covers[0].Id,
            Origin + "/media/catalog/" + gallery.Id
        };

        var categoryImages = new[]
        {
            Origin + "/media/catalog/" + categoryHero.Id,
            Origin + "/media/catalog/" + categoryGallery.Id
        };

        var forbiddenImages = covers.Skip(1)
            .Select(i => Origin + "/media/catalog/" + i.Id)
            .Append(Origin + "/media/catalog/" + orphanGallery.Id)
            .ToArray();

        var urls = await ReadUrlsAsync(
            db,
            new Dictionary<string, string[]>
            {
                [Origin + "/es/acabados/" + live.Slug] =
                    liveImages,

                [Origin + "/en/finishes/" + live.Slug] =
                    liveImages,

                [Origin + "/es/acabados/categoria/" +
                    category.PublicSlug] = categoryImages,

                [Origin + "/en/finishes/category/" +
                    category.PublicSlug] = categoryImages
            },
            forbiddenImages);

        Assert.Contains(
            Origin + "/es/acabados/" + live.Slug, urls);

        Assert.Contains(
            Origin + "/en/finishes/" + live.Slug, urls);

        Assert.DoesNotContain(
            Origin + "/de/oberflaechen/" + live.Slug, urls);

        Assert.Contains(
            Origin + "/es/acabados/categoria/" +
                category.PublicSlug, urls);

        Assert.Contains(
            Origin + "/en/finishes/category/" +
                category.PublicSlug, urls);

        Assert.DoesNotContain(
            Origin + "/de/oberflaechen/kategorie/" +
                category.PublicSlug, urls);

        foreach (var product in new[]
        {
            hidden, archived, noCover
        })
        {
            Assert.DoesNotContain(
                urls, url => url.EndsWith(
                    "/" + product.Slug,
                    StringComparison.Ordinal));
        }

        live.IsPublished = false;
        await db.SaveChangesAsync();

        var updated = await ReadUrlsAsync(
            db,
            forbiddenImages: forbiddenImages
                .Concat(liveImages)
                .ToArray());

        Assert.DoesNotContain(
            Origin + "/es/acabados/" + live.Slug, updated);
    }

    [Fact]
    public async Task Sitemap_UsesPublishedProjectsWithCover()
    {
        await using var db = fixture.CreateDbContext();

        var live = Project(published: true, cover: true);
        var hidden = Project(published: false, cover: true);
        var noCover = Project(published: true, cover: false);

        var gallery = new PublicProjectImage
        {
            Role = "ProjectGallery",
            StorageKey = Unique("gallery"),
            ContentType = "image/jpeg",
            Width = 1200,
            Height = 900,
            FileSizeBytes = 512,
            DisplayOrder = 1,
            CreatedAtUtc = DateTime.UtcNow
        };

        live.Images.Add(gallery);

        db.Set<PublicProject>().AddRange(
            live, hidden, noCover);

        await db.SaveChangesAsync();

        var liveImages = new[]
        {
            Origin + "/api/public/projects/images/" +
                live.Images.Single(i => i.Role == "ProjectCover").Id,

            Origin + "/api/public/projects/images/" + gallery.Id
        };

        var forbiddenImages = hidden.Images
            .Select(i =>
                Origin + "/api/public/projects/images/" + i.Id)
            .ToArray();

        var urls = await ReadUrlsAsync(
            db,
            new Dictionary<string, string[]>
            {
                [Origin + "/es/proyectos/" + live.Slug] =
                    liveImages,

                [Origin + "/en/projects/" + live.Slug] =
                    liveImages
            },
            forbiddenImages);

        Assert.Contains(
            Origin + "/es/proyectos/" + live.Slug, urls);

        Assert.Contains(
            Origin + "/en/projects/" + live.Slug, urls);

        Assert.DoesNotContain(
            Origin + "/de/projekte/" + live.Slug, urls);

        Assert.DoesNotContain(
            urls, url => url.EndsWith(
                "/" + hidden.Slug,
                StringComparison.Ordinal));

        Assert.DoesNotContain(
            urls, url => url.EndsWith(
                "/" + noCover.Slug,
                StringComparison.Ordinal));

        live.IsPublished = false;
        await db.SaveChangesAsync();

        var updated = await ReadUrlsAsync(
            db,
            forbiddenImages: forbiddenImages
                .Concat(liveImages)
                .ToArray());

        Assert.DoesNotContain(
            Origin + "/es/proyectos/" + live.Slug, updated);
    }

    [Fact]
    public async Task Sitemap_ConcurrentRequestsShareOneGeneration()
    {
        await using var db = fixture.CreateDbContext();

        var connection = db.Database.GetConnectionString();

        Assert.False(string.IsNullOrWhiteSpace(connection));

        var counter = new QueryCounter();

        var services = new ServiceCollection();

        services.AddMemoryCache();

        services.AddDbContext<RevestikDbContext>(options =>
            options.UseSqlServer(connection)
                .AddInterceptors(counter));

        services.AddSingleton<PublicSeoSitemapService>();

        await using var provider =
            services.BuildServiceProvider();

        var service = provider.GetRequiredService<
            PublicSeoSitemapService>();

        Assert.Null(await service.BuildAsync("http://localhost"));
        Assert.Equal(0, counter.Reads);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 8)
                .Select(_ => service.BuildAsync(Origin)));

        Assert.NotNull(results[0]);

        Assert.All(results, xml =>
            Assert.Equal(results[0], xml));

        Assert.Equal(3, counter.Reads);

        var cached = await service.BuildAsync(Origin);

        Assert.Equal(results[0], cached);
        Assert.Equal(3, counter.Reads);
    }

    private sealed class QueryCounter : DbCommandInterceptor
    {
        private int reads;

        public int Reads => Volatile.Read(ref reads);

        public override ValueTask<InterceptionResult<DbDataReader>>
            ReaderExecutingAsync(
                DbCommand command,
                CommandEventData eventData,
                InterceptionResult<DbDataReader> result,
                CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref reads);

            return base.ReaderExecutingAsync(
                command, eventData, result, cancellationToken);
        }
    }

    private static PublicCatalogProduct Product(bool published)
    {
        var product = new PublicCatalogProduct
        {
            Slug = Unique("material"),
            IsPublished = published,
            CreatedAtUtc = DateTime.UtcNow
        };

        product.Translations.Add(new()
        {
            LanguageCode = "es",
            Name = "Porcelanato",
            Description = "Acabado mate"
        });

        product.Translations.Add(new()
        {
            LanguageCode = "en",
            Name = "Porcelain tile",
            Description = "Matte finish"
        });

        product.Translations.Add(new()
        {
            LanguageCode = "de",
            Name = "Fliese",
            Description = ""
        });

        return product;
    }

    private static PublicProject Project(
        bool published, bool cover)
    {
        var project = new PublicProject
        {
            Slug = Unique("portfolio"),
            TypeCode = "residential",
            IsPublished = published,
            CreatedAtUtc = DateTime.UtcNow
        };

        project.Translations.Add(new()
        {
            LanguageCode = "es",
            Name = "Proyecto residencial",
            Description = "Acabados seleccionados"
        });

        project.Translations.Add(new()
        {
            LanguageCode = "en",
            Name = "Residential project",
            Description = "Selected finishes"
        });

        if (cover)
        {
            project.Images.Add(new()
            {
                Role = "ProjectCover",
                StorageKey = Unique("cover"),
                ContentType = "image/jpeg",
                Width = 1200,
                Height = 900,
                FileSizeBytes = 512,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        return project;
    }

    private static PublicCatalogImage CatalogImage(string role)
        => new()
        {
            Role = role,
            StorageKey = Unique("image"),
            ContentType = "image/jpeg",
            Width = 600,
            Height = 400,
            FileSizeBytes = 512,
            DisplayOrder = 1,
            CreatedAtUtc = DateTime.UtcNow
        };

    private sealed class SitemapImageReadCounter
        : DbCommandInterceptor
    {
        public int Reads { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>>
            ReaderExecutingAsync(
                DbCommand command,
                CommandEventData eventData,
                InterceptionResult<DbDataReader> result,
                CancellationToken cancellationToken = default)
        {
            Reads++;

            return base.ReaderExecutingAsync(
                command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<DbDataReader>
            ReaderExecuting(
                DbCommand command,
                CommandEventData eventData,
                InterceptionResult<DbDataReader> result)
        {
            Reads++;

            return base.ReaderExecuting(
                command, eventData, result);
        }
    }

    private static async Task<string[]> ReadUrlsAsync(
        Revestik.Api.Data.RevestikDbContext db,
        IReadOnlyDictionary<string, string[]>? expectedImages = null,
        IReadOnlyList<string>? forbiddenImages = null)
    {
        var counter = new SitemapImageReadCounter();

        var options = new DbContextOptionsBuilder<RevestikDbContext>()
            .UseSqlServer(db.Database.GetConnectionString()!)
            .AddInterceptors(counter)
            .Options;

        // Use the same temporary SQL database, but a fresh
        // no-tracking read context. No additional application host.
        await using var readDb = new RevestikDbContext(options);

        var entries =
            await PublicSeoSitemapService.ReadEntriesAsync(readDb);

        Assert.Equal(3, counter.Reads);

        Console.WriteLine(
            $"SEO_SITEMAP_IMAGE_SQL_READS: {counter.Reads}");

        var xml = PublicSeoSitemap.Build(Origin, entries);

        Assert.NotNull(xml);

        XNamespace ns =
            "http://www.sitemaps.org/schemas/sitemap/0.9";

        XNamespace imageNs =
            "http://www.google.com/schemas/sitemap-image/1.1";

        var nodes = XDocument.Parse(xml)
            .Root!
            .Elements(ns + "url")
            .ToArray();

        var urls = nodes
            .Select(url => url.Element(ns + "loc")!.Value)
            .ToArray();

        if (expectedImages is not null)
        {
            foreach (var expected in expectedImages)
            {
                var node = Assert.Single(nodes, url =>
                    url.Element(ns + "loc")!.Value == expected.Key);

                Assert.Equal(
                    expected.Value,
                    node.Elements(imageNs + "image")
                        .Select(i =>
                            i.Element(imageNs + "loc")!.Value)
                        .ToArray());
            }
        }

        if (forbiddenImages is not null)
        {
            var allImages = nodes
                .SelectMany(url =>
                    url.Elements(imageNs + "image"))
                .Select(i =>
                    i.Element(imageNs + "loc")!.Value)
                .ToArray();

            foreach (var forbidden in forbiddenImages)
                Assert.DoesNotContain(forbidden, allImages);
        }

        Assert.Contains(Origin + "/es", urls);
        Assert.Contains(Origin + "/en", urls);
        Assert.Contains(Origin + "/de", urls);
        Assert.Equal(urls.Length, urls.Distinct().Count());

        return urls;
    }
}
