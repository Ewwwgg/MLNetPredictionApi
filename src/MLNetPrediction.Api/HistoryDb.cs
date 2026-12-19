using Microsoft.EntityFrameworkCore;

namespace MLNetPrediction.Api;

public sealed class StoredPrediction
{
    public long Id { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public float PredictedStrengthMpa { get; set; }
    public ModelInput Input { get; set; } = new();
}

public sealed class HistoryDb(DbContextOptions<HistoryDb> options) : DbContext(options)
{
    public DbSet<StoredPrediction> Predictions => Set<StoredPrediction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<StoredPrediction>().OwnsOne(row => row.Input);
        builder.Entity<StoredPrediction>().Navigation(row => row.Input).IsRequired();
        builder.Entity<StoredPrediction>().HasIndex(row => new { row.CreatedAtUtc, row.Id }).IsDescending();
    }
}

public sealed record HistoryOptions(bool Enabled);
