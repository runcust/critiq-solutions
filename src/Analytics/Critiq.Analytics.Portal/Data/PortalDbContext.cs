using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Critiq.Analytics.Portal.Data;

public sealed class PortalDbContext(DbContextOptions<PortalDbContext> options) : IdentityDbContext<PortalUser>(options)
{
    public DbSet<ClientSite> ClientSites => Set<ClientSite>();
    public DbSet<ClientReport> Reports => Set<ClientReport>();
    public DbSet<ReportActivity> ReportActivity => Set<ReportActivity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("insights");

        builder.Entity<ClientSite>(e =>
        {
            e.HasIndex(s => s.MatomoSiteId).IsUnique();
        });

        builder.Entity<ClientReport>(e =>
        {
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.SnapshotJson).IsRequired();
            e.Property(r => r.CreatedBy).HasMaxLength(256);
            e.Property(r => r.UpdatedBy).HasMaxLength(256);
            e.Property(r => r.ApprovedBy).HasMaxLength(256);
            e.Property(r => r.SentTo).HasMaxLength(1000);

            // One report per site and period, which also keeps the monthly job idempotent.
            e.HasIndex(r => new { r.ClientSiteId, r.PeriodStart, r.PeriodEnd }).IsUnique();
            e.HasIndex(r => r.Status);
            e.HasOne(r => r.ClientSite).WithMany(s => s.Reports).HasForeignKey(r => r.ClientSiteId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(r => r.Activity).WithOne().HasForeignKey(a => a.ClientReportId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ReportActivity>(e => e.Property(a => a.User).HasMaxLength(256));
    }
}
