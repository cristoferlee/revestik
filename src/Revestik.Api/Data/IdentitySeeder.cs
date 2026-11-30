using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Revestik.Api.Authorization;

namespace Revestik.Api.Data;

public static class IdentitySeeder
{
    public static async Task InitializeIdentityAsync(
        this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();

        var roleManager =
            scope.ServiceProvider.GetRequiredService<
                RoleManager<IdentityRole>>();

        // Use a single read for the common, already-provisioned case.
        // Keep RoleManager's original repair path for missing or obsolete roles.
        if (roleManager.SupportsQueryableRoles)
        {
            var required = RoleNames.All.Append(RoleNames.PublicCustomer)
                .Select(name => roleManager.NormalizeKey(name)).ToArray();
            var obsolete = RoleNames.Obsolete
                .Select(name => roleManager.NormalizeKey(name)).ToArray();
            var relevant = required.Concat(obsolete).ToArray();

            if (relevant.All(name => !string.IsNullOrEmpty(name)))
            {
                var existing = await roleManager.Roles.AsNoTracking()
                    .Where(role => relevant.Contains(role.NormalizedName))
                    .Select(role => role.NormalizedName)
                    .ToListAsync();

                // Require exact normalized matches and no extra matching rows.
                // Collation-equivalent but noncanonical names fall back to
                // RoleManager rather than changing its lookup semantics.
                if (existing.Count == required.Length &&
                    required.All(name => existing.Contains(name, StringComparer.Ordinal)) &&
                    !obsolete.Any(name => existing.Contains(name, StringComparer.Ordinal)))
                {
                    return;
                }
            }
        }

        foreach (var roleName in RoleNames.Obsolete)
        {
            var obsoleteRole =
                await roleManager.FindByNameAsync(roleName);

            if (obsoleteRole is null)
            {
                continue;
            }

            var result = await roleManager.DeleteAsync(obsoleteRole);

            if (!result.Succeeded)
            {
                ThrowRoleOperationException(
                    roleName,
                    "deleted",
                    result.Errors);
            }
        }

        // PublicCustomer is seeded separately; RoleNames.All remains employee-only.
        foreach (var roleName in RoleNames.All.Append(RoleNames.PublicCustomer))
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole(roleName));

            if (!result.Succeeded)
            {
                ThrowRoleOperationException(
                    roleName,
                    "created",
                    result.Errors);
            }
        }
    }

    private static void ThrowRoleOperationException(
        string roleName,
        string operation,
        IEnumerable<IdentityError> identityErrors)
    {
        var errors = string.Join(
            "; ",
            identityErrors.Select(error => error.Description));

        throw new InvalidOperationException(
            $"Role '{roleName}' could not be {operation}: {errors}");
    }
}
