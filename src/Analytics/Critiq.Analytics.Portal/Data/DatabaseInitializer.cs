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
        if (await users.Users.AnyAsync())
        {
            return;
        }

        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];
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
}
