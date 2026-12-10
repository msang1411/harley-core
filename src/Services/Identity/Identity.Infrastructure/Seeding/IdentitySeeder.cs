using BuildingBlocks.Common.Authorization;
using Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Seeding;

/// <summary>
/// Idempotent start-up seeding: makes sure every role exists and that a super-admin exists.
/// Safe to run on every start.
/// </summary>
public sealed class IdentitySeeder(
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<SuperAdminOptions> options,
    ILogger<IdentitySeeder> logger)
{
    public async Task SeedAsync()
    {
        await SeedRolesAsync();
        await SeedSuperAdminAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (var name in AppRoles.All)
        {
            if (await roleManager.RoleExistsAsync(name))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(name));
            if (result.Succeeded)
            {
                logger.LogInformation("Created role {Role}", name);
            }
            else
            {
                logger.LogWarning("Could not create role {Role}: {Errors}",
                    name, string.Join(", ", result.Errors.Select(e => e.Code)));
            }
        }
    }

    private async Task SeedSuperAdminAsync()
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Email) || string.IsNullOrWhiteSpace(settings.Password))
        {
            logger.LogInformation("No super-admin credentials configured; skipping super-admin seeding");
            return;
        }

        var existing = await userManager.GetUsersInRoleAsync(AppRoles.SuperAdmin);
        if (existing.Count > 0)
        {
            return;
        }

        if (await userManager.FindByEmailAsync(settings.Email) is not null)
        {
            logger.LogWarning(
                "Super-admin seeding skipped: an account with the configured email already exists. " +
                "Use a different email or grant the role directly in the database.");
            return;
        }

        var user = new ApplicationUser
        {
            UserName = settings.Email,
            Email = settings.Email,
            EmailConfirmed = true,
            DisplayName = settings.DisplayName
        };

        var created = await userManager.CreateAsync(user, settings.Password);
        if (!created.Succeeded)
        {
            logger.LogError("Could not create the super-admin: {Errors}",
                string.Join(", ", created.Errors.Select(e => e.Code)));
            return;
        }

        await userManager.AddToRoleAsync(user, AppRoles.SuperAdmin);
        logger.LogWarning("Super-admin account {UserId} was created", user.Id);
    }
}