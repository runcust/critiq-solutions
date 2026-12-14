using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Critiq.Analytics.Portal.Data;

/// <summary>
/// Migrations target SQL Server (production on SmarterASP). Local development on SQLite
/// creates the schema directly, so no SQLite migrations are kept.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer("Server=(local);Database=CritiqInsights;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new PortalDbContext(options);
    }
}
