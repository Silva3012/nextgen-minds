using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Missions.Model;

namespace NextGenMinds.Api.Modules.Missions.Persistence;

public static class MissionsModelConfiguration
{
    public const string Schema = "missions";

    public static ModelBuilder ApplyMissionsModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QuestAssignment>(assignment =>
        {
            assignment.ToTable("QuestAssignments", Schema);
            assignment.HasKey(a => a.Id);
            assignment.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            // A backstop for the approval's conditional status change: a Quest can never be assigned twice.
            assignment.HasIndex(a => a.QuestId).IsUnique();
            assignment.HasIndex(a => new { a.FamilyId, a.ChildId });
        });

        return modelBuilder;
    }
}
