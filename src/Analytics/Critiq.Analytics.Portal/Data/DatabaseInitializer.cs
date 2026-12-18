using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Data;

/// <summary>Creates or migrates the database and seeds roles and the first admin.</summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();

        if (db.Database.IsSqlServer())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
        {
            if (!await roles.RoleExistsAsync(role))
            {
                await roles.CreateAsync(new IdentityRole(role));
            }
        }

        // With sample data on, add a demo client so the dashboard has something to show.
        if (configuration.GetValue<bool>("Matomo:UseSampleData") && !await db.ClientSites.AnyAsync())
        {
            db.ClientSites.Add(new ClientSite
            {
                ClientName = "Baltimore Caribbean Carnival",
                Name = "baltimorecarnival.org (sample data)",
                Url = "https://baltimorecarnival.org",
                MatomoSiteId = 1,
                ReportRecipients = "carnival-team@example.com",
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (configuration.GetValue<bool>("Seed:ResetAdminPassword"))
        {
            await ResetAdminPasswordAsync(users, email, password, logger);
            return;
        }

        if (await users.Users.AnyAsync())
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No users exist. Set Seed:AdminEmail and Seed:AdminPassword to create the first admin.");
            return;
        }

        var admin = new PortalUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = "Administrator" };
        var result = await users.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Could not create the seed admin: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        await users.AddToRolesAsync(admin, Roles.All);
        logger.LogInformation("Created seed admin {Email}. Remove Seed:AdminPassword from configuration now.", email);
    }

    /// <summary>
    /// One-time recovery for a lost admin password: sets Seed:AdminPassword on the Seed:AdminEmail account,
    /// unlocks it and makes sure it is an admin. Turned on by Seed:ResetAdminPassword=true, which the deploy
    /// workflow adds only for a run with "reset-admin-password" ticked, so the next deploy removes it again.
    /// </summary>
    private static async Task ResetAdminPasswordAsync(UserManager<PortalUser> users, string? email, string? password, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Seed:ResetAdminPassword needs Seed:AdminEmail and Seed:AdminPassword.");
        }

        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new PortalUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = "Administrator" };
            Check(await users.CreateAsync(admin, password));
        }
        else
        {
            var token = await users.GeneratePasswordResetTokenAsync(admin);
            Check(await users.ResetPasswordAsync(admin, token, password));
            Check(await users.SetLockoutEndDateAsync(admin, null));
            Check(await users.ResetAccessFailedCountAsync(admin));
        }

        foreach (var role in Roles.All)
        {
            if (!await users.IsInRoleAsync(admin, role))
            {
                Check(await users.AddToRoleAsync(admin, role));
            }
        }

        logger.LogWarning("Reset the password of admin {Email} from Seed:AdminPassword.", email);

        static void Check(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Could not reset the admin password: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}
