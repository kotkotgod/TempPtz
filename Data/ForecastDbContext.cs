using Microsoft.EntityFrameworkCore;
using WeatherForecast.Forecast;

namespace WeatherForecast.Data;

internal sealed class ForecastDbContext : DbContext
{
    public DbSet<ForecastDay> Days => Set<ForecastDay>();

    public static string DatabasePath { get; } =
        Path.Combine(AppContext.BaseDirectory, "forecast.db");

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source={DatabasePath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ForecastDay>(entity =>
        {
            entity.ToTable("ForecastDays");
            entity.HasKey(x => x.Date);
            entity.Property(x => x.Night).IsRequired();
            entity.Property(x => x.Morning).IsRequired();
            entity.Property(x => x.Day).IsRequired();
            entity.Property(x => x.Evening).IsRequired();
        });
    }
}
