using Microsoft.EntityFrameworkCore;
using SchwabAdvisory.Shared.Infrastructure.Models;

namespace SchwabAdvisory.Shared.Infrastructure.Data;

public class SchwabAdvisoryDbContext : DbContext
{
    public SchwabAdvisoryDbContext(DbContextOptions<SchwabAdvisoryDbContext> options) : base(options)
    {
    }

    public DbSet<Account> Accounts { get; set; }
    public DbSet<Portfolio> Portfolios { get; set; }
    public DbSet<Holding> Holdings { get; set; }
    public DbSet<ExperimentHistory> ExperimentHistory { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AccountNumber).HasMaxLength(20).IsRequired();
            entity.Property(e => e.ClientName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Balance).HasPrecision(18, 2);
            entity.HasIndex(e => e.AccountNumber).IsUnique();
            
            // PostgreSQL specific: Convert enum to string
            entity.Property(e => e.AccountType)
                  .HasConversion<string>();
        });

        modelBuilder.Entity<Portfolio>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.TotalValue).HasPrecision(18, 2);
            entity.HasMany(e => e.Holdings)
                  .WithOne()
                  .HasForeignKey(h => h.PortfolioId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Holding>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Symbol).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Price).HasPrecision(18, 4);
            entity.Property(e => e.MarketValue).HasPrecision(18, 2);
            
            // PostgreSQL specific: Convert enum to string
            entity.Property(e => e.Type)
                  .HasConversion<string>();
        });

        modelBuilder.Entity<ExperimentHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ExperimentId).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Type).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ErrorMessage).HasMaxLength(1000);
            entity.HasIndex(e => e.ExperimentId);
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.Status);
        });

        base.OnModelCreating(modelBuilder);
    }
}