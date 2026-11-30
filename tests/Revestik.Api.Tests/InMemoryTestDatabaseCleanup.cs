using Microsoft.EntityFrameworkCore;

namespace Revestik.Api.Tests;

// The test owns and disposes its context separately. Clear the unique
// InMemory store before that disposal, even if the test body throws.
internal sealed class InMemoryTestDatabaseCleanup : IAsyncDisposable
{
    private readonly DbContext context;

    public InMemoryTestDatabaseCleanup(DbContext context)
    {
        if (!context.Database.IsInMemory())
        {
            throw new InvalidOperationException(
                "This cleanup is only for isolated EF Core InMemory test databases.");
        }

        this.context = context;
    }

    public async ValueTask DisposeAsync()
    {
        await context.Database.EnsureDeletedAsync();
    }
}
