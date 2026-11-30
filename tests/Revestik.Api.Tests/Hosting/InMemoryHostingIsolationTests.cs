using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Revestik.Api.Data;

namespace Revestik.Api.Tests.Hosting;

public sealed class InMemoryHostingIsolationTests
{
    [Fact]
    public async Task ContextsShareDataWithinFactory_ButNotAcrossFactories()
    {
        await using var first = new RevestikWebApplicationFactory("Development");
        await using var second = new RevestikWebApplicationFactory("Development");
        var roleName = $"TestIsolation-{Guid.NewGuid():N}";

        await using (var scope = first.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RevestikDbContext>();
            Assert.True(db.Database.IsInMemory());
            db.Roles.Add(new IdentityRole(roleName)
            {
                NormalizedName = roleName.ToUpperInvariant()
            });
            await db.SaveChangesAsync();
        }

        await using (var scope = first.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RevestikDbContext>();
            Assert.True(await db.Roles.AnyAsync(role => role.Name == roleName));
        }

        await using (var scope = second.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RevestikDbContext>();
            Assert.True(db.Database.IsInMemory());
            Assert.False(await db.Roles.AnyAsync(role => role.Name == roleName));
        }
    }
}
