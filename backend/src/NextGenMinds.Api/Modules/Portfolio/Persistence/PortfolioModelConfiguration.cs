using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Persistence;

public static class PortfolioModelConfiguration
{
    public const string Schema = "portfolio";

    public static ModelBuilder ApplyPortfolioModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredEvidence>(evidence =>
        {
            evidence.ToTable("Evidence", Schema);
            evidence.HasKey(e => e.Id);
            evidence.Property(e => e.Kind).HasConversion<string>().HasMaxLength(10);
            evidence.Property(e => e.Status).HasConversion<string>().HasMaxLength(10);
            evidence.Property(e => e.ContentType).HasMaxLength(100);
            evidence.Property(e => e.BlobName).HasMaxLength(120);
            // No ids to other modules' tables, so no foreign keys: Portfolio only keeps the assignment id and mission key.
            evidence.HasIndex(e => new { e.AssignmentId, e.MissionKey });
            evidence.HasIndex(e => new { e.FamilyId, e.ChildId });
        });

        modelBuilder.Entity<Reflection>(reflection =>
        {
            reflection.ToTable("Reflections", Schema);
            reflection.HasKey(r => r.Id);
            reflection.Property(r => r.Text).HasMaxLength(ReflectionRules.MaxLength);
            reflection.HasIndex(r => new { r.AssignmentId, r.MissionKey }).IsUnique();
        });

        return modelBuilder;
    }
}
