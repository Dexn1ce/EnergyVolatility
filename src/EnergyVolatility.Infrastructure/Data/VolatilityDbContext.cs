
using EnergyVolatility.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace EnergyVolatility.Infrastructure.Data;

public class VolatilityDbContext : DbContext
{
    public VolatilityDbContext(
        DbContextOptions<VolatilityDbContext> options
    ) : base(options)
    {
    }

    public DbSet<Underlying> Underlyings => Set<Underlying>();

    public DbSet<OptionContract> OptionContracts
        => Set<OptionContract>();

    public DbSet<MarketSnapshot> MarketSnapshots
        => Set<MarketSnapshot>();

    public DbSet<OptionQuote> OptionQuotes
        => Set<OptionQuote>();

    public DbSet<RateCurve> RateCurves
        => Set<RateCurve>();

    public DbSet<RatePoint> RatePoints
        => Set<RatePoint>();

    public DbSet<ImpliedVolatility> ImpliedVolatilities
        => Set<ImpliedVolatility>();

    public DbSet<VolatilitySurface> VolatilitySurfaces
        => Set<VolatilitySurface>();

    public DbSet<VolatilitySurfacePoint> VolatilitySurfacePoints
        => Set<VolatilitySurfacePoint>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Underlying>()
            .ToTable("underlyings")
            .HasIndex(x => x.Symbol)
            .IsUnique();

        modelBuilder.Entity<OptionContract>()
            .ToTable("option_contracts")
            .HasIndex(x => x.ContractSymbol)
            .IsUnique();

        modelBuilder.Entity<OptionContract>()
            .HasIndex(x => new
            {
                x.UnderlyingId,
                x.ExpirationDate,
                x.StrikePrice
            });

        modelBuilder.Entity<MarketSnapshot>()
            .ToTable("market_snapshots")
            .HasIndex(x => new
            {
                x.UnderlyingId,
                x.ObservationTimestamp
            });

        modelBuilder.Entity<MarketSnapshot>()
            .HasIndex(x => new { x.UnderlyingId, x.CollectionId });

        modelBuilder.Entity<OptionQuote>()
            .ToTable("option_quotes")
            .HasIndex(x => new
            {
                x.OptionContractId,
                x.MarketSnapshotId
            })
            .IsUnique();

        modelBuilder.Entity<RateCurve>()
            .ToTable("rate_curves")
            .HasIndex(x => new
            {
                x.CurveDate,
                x.Currency,
                x.CurveType
            })
            .IsUnique();

        modelBuilder.Entity<RatePoint>()
            .ToTable("rate_points")
            .HasIndex(x => new
            {
                x.RateCurveId,
                x.Tenor
            })
            .IsUnique();

        modelBuilder.Entity<ImpliedVolatility>()
            .ToTable("implied_volatilities")
            .HasIndex(x => x.OptionQuoteId)
            .IsUnique();

        modelBuilder.Entity<VolatilitySurface>()
            .ToTable("volatility_surfaces")
            .HasIndex(x => new
            {
                x.UnderlyingId,
                x.ValuationTimestamp,
                x.InterpolationMethod
            })
            .IsUnique();

        modelBuilder.Entity<VolatilitySurfacePoint>()
            .ToTable("volatility_surface_points")
            .HasIndex(x => new
            {
                x.VolatilitySurfaceId,
                x.StrikePrice,
                x.ExpirationDate
            })
            .IsUnique();

        // Convert property names into snake_case
        // without requiring an additional NuGet package.

        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(
                    ToSnakeCase(property.Name)
                );
            }
        }
    }

    private static string ToSnakeCase(string name)
    {
        return Regex.Replace(
            name,
            "([a-z0-9])([A-Z])",
            "$1_$2"
        ).ToLowerInvariant();
    }
}
