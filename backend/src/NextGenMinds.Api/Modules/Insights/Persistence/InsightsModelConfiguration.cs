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
            // A Quest's cost adds up the calls of its request. No foreign key: the request belongs to another module.
            log.HasIndex(l => l.QuestRequestId);
        });

        modelBuilder.Entity<UsageEvent>(usage =>
        {
            usage.ToTable("UsageEvents", Schema);
            usage.HasKey(e => e.Id);
            usage.Property(e => e.Kind).HasConversion<string>().HasMaxLength(30);
            // No foreign keys: the ids belong to other modules. Pilot numbers count by kind over time, and by family.
            usage.HasIndex(e => new { e.Kind, e.OccurredAt });
            usage.HasIndex(e => new { e.FamilyId, e.OccurredAt });
        });

        return modelBuilder;
    }
}
