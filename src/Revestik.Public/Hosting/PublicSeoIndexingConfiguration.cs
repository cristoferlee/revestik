using Microsoft.Extensions.Configuration;
using Revestik.Public;

namespace Revestik.Public.Hosting;

/// <summary>
/// Immutable, host-scoped prerequisites for a future commercial SEO release.
/// Resolving these settings does not change robots directives or discovery endpoints.
/// </summary>
public sealed class PublicSeoIndexingConfiguration
{
    public const string EnabledKey = "PublicSite:IndexingEnabled";
    public const string BaseUrlKey = "PublicSite:BaseUrl";
    public const string ApprovedPublicOrigin = "https://revestikcr.com";

    public string? PublicOrigin { get; }
    public bool CanEnableCommercialIndexing { get; }

    private PublicSeoIndexingConfiguration(
        string? publicOrigin, bool canEnableCommercialIndexing)
    {
        PublicOrigin = publicOrigin;
        CanEnableCommercialIndexing = canEnableCommercialIndexing;
    }

    public static PublicSeoIndexingConfiguration Resolve(
        IConfiguration configuration, bool isProduction)
    {
        var origin = PublicSeoUrls.ValidatedPublicOrigin(
            configuration[BaseUrlKey]);

        // Missing or malformed flags are disabled, not startup failures.
        // A valid HTTPS origin alone is not approval for another domain.
        var canEnable = isProduction &&
            bool.TryParse(configuration[EnabledKey], out var requested) &&
            requested &&
            string.Equals(origin, ApprovedPublicOrigin,
                StringComparison.OrdinalIgnoreCase);

        return new PublicSeoIndexingConfiguration(origin, canEnable);
    }
}
