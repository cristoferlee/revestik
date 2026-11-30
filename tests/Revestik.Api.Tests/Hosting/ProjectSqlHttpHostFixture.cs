namespace Revestik.Api.Tests.Hosting;

/// <summary>
/// Owns one isolated SQL database and one Development HTTP host per xUnit class.
/// The host is disposed before the database is removed. Each test creates its own client.
/// </summary>
public sealed class ProjectSqlHttpHostFixture : IAsyncLifetime
{
    public SqlServerIntegrationTestFixture Sql { get; } = new();

    private RevestikWebApplicationFactory? factory;
    private bool sqlInitialized;

    public RevestikWebApplicationFactory Factory => factory ??
        throw new InvalidOperationException("The project SQL host fixture has not been initialized.");

    public async Task InitializeAsync()
    {
        await Sql.InitializeAsync();
        sqlInitialized = true;
        factory = new RevestikWebApplicationFactory("Development", Sql.ConnectionString);
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (factory is not null)
                await factory.DisposeAsync();
        }
        finally
        {
            if (sqlInitialized)
                await Sql.DisposeAsync();
        }
    }
}
