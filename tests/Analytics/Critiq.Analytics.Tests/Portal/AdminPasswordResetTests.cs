using Critiq.Analytics.Portal.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Critiq.Analytics.Tests.Portal;

public sealed class AdminPasswordResetTests : IDisposable
{
    private const string Email = "admin@critiq.test";
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"critiq-reset-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task Reset_flag_sets_the_seed_password_and_unlocks_the_admin()
    {
        await using (var first = Start("First-password-123", reset: false))
        {
            using var scope = first.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
            var admin = await users.FindByEmailAsync(Email);
            Assert.NotNull(admin);
            await users.SetLockoutEndDateAsync(admin, DateTimeOffset.UtcNow.AddHours(1));
        }

        // Without the flag a changed seed password is ignored, because the admin already exists.
        await using (var unchanged = Start("Second-password-456", reset: false))
        {
            Assert.True(await CheckAsync(unchanged, "First-password-123"));
        }

        await using var reset = Start("Second-password-456", reset: true);
        Assert.True(await CheckAsync(reset, "Second-password-456"));
        Assert.False(await CheckAsync(reset, "First-password-123"));

        using var check = reset.Services.CreateScope();
        var manager = check.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var unlocked = await manager.FindByEmailAsync(Email);
        Assert.NotNull(unlocked);
        Assert.False(await manager.IsLockedOutAsync(unlocked));
        Assert.True(await manager.IsInRoleAsync(unlocked, Roles.Admin));
    }

    private WebApplicationFactory<Program> Start(string password, bool reset)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // "Testing" skips the database initializer, which is what this test exercises.
            builder.UseEnvironment("Staging");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:Portal", $"Data Source={_dbPath};Pooling=False");
            builder.UseSetting("Matomo:TokenAuth", "test");
            builder.UseSetting("Portal:MonthlyDrafts:Enabled", "false");
            builder.UseSetting("DataProtection:KeysPath", Path.Combine(Path.GetTempPath(), "critiq-insights-test-keys"));
            builder.UseSetting("Seed:AdminEmail", Email);
            builder.UseSetting("Seed:AdminPassword", password);
            builder.UseSetting("Seed:ResetAdminPassword", reset ? "true" : "false");
        });
        _ = factory.Server; // starts the app, which runs the database initializer
        return factory;
    }

    private static async Task<bool> CheckAsync(WebApplicationFactory<Program> app, string password)
    {
        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PortalUser>>();
        var admin = await users.FindByEmailAsync(Email);
        return admin is not null && await users.CheckPasswordAsync(admin, password);
    }

    public void Dispose() => File.Delete(_dbPath);
}
