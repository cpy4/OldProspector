using Microsoft.EntityFrameworkCore;
using OldProspector.Models;

namespace OldProspector.Data;

public class ProspectDbContext : DbContext
{
    public ProspectDbContext(DbContextOptions<ProspectDbContext> options) : base(options)
    {
    }
    public DbSet<Business> Businesses { get; set; }
    public DbSet<TechSignal> TechSignals { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Create index on Name + City for deduplication
        modelBuilder.Entity<Business>()
            .HasIndex(b => new { b.Name, b.City })
            .IsUnique();

        // Index on OutdatedScore for fast sorting
        modelBuilder.Entity<Business>()
            .HasIndex(b => b.OutdatedScore);

        // Relationship: Business has many TechSignals
        modelBuilder.Entity<TechSignal>()
            .HasOne(t => t.Business)
            .WithMany(b => b.TechSignals)
            .HasForeignKey(t => t.BusinessId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}