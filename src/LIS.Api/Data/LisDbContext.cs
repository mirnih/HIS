using LIS.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LIS.Api.Data;

public class LisDbContext : DbContext
{
    public LisDbContext(DbContextOptions<LisDbContext> options) : base(options) { }

    public DbSet<LisConfiguration> Configurations => Set<LisConfiguration>();
    public DbSet<PerformedAnalysis> PerformedAnalyses => Set<PerformedAnalysis>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PerformedAnalysis>()
            .HasIndex(x => x.ServiceRequestId)
            .IsUnique();

        modelBuilder.Entity<PerformedAnalysis>()
            .HasIndex(x => x.ObservationId)
            .IsUnique();
    }
}
