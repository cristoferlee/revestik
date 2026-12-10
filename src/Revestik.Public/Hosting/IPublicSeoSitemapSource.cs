namespace Revestik.Public.Hosting;

/// <summary>
/// Optional published-content sitemap source supplied by the unified API host.
/// A null result means that a complete, current sitemap is not available.
/// </summary>
public interface IPublicSeoSitemapSource
{
    Task<string?> BuildAsync(string? configuredOrigin, CancellationToken ct = default);
}
