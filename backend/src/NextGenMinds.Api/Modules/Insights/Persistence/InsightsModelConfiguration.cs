using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Insights.Model;

namespace NextGenMinds.Api.Modules.Insights.Persistence;

public static class InsightsModelConfiguration
{
    public const string Schema = "insights";

    public static ModelBuilder ApplyInsightsModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AiCallLog>(log =>
        {
            log.ToTable("AiCallLogs", Schema);
            log.HasKey(l => l.Id);
            log.Property(l => l.Purpose).HasMaxLength(60).IsRequired();
            log.Property(l => l.PromptVersion).HasMaxLength(20).IsRequired();
            log.Property(l => l.Model).HasMaxLength(100).IsRequired();
            log.Property(l => l.Outcome).HasMaxLength(30).IsRequired();
            log.Property(l => l.CostUsd).HasPrecision(18, 6);
            log.Property(l => l.RejectionCodes).HasColumnType("text[]");
            // The monthly cost total reads by time.
            log.HasIndex(l => l.CreatedAt);
        });

        return modelBuilder;
    }
}
