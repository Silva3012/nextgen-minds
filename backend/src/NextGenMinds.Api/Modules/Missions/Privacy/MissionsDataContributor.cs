using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Missions.Privacy;

/// <summary>The Missions module's part of export and delete (D-031): each child's assignments and the missions they finished.</summary>
public sealed class MissionsDataContributor(AppDbContext db) : IFamilyDataExporter, IFamilyDataEraser
{
    public int Order => FamilyDataOrder.Missions;

    public async Task ExportAsync(Guid familyId, IFamilyExportWriter writer, CancellationToken cancellationToken)
    {
        var assignments = await db.QuestAssignments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(a => a.FamilyId == familyId)
            .OrderBy(a => a.CreatedAt)
            .ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);
        var progress = (await db.MissionProgress
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(p => p.FamilyId == familyId)
                .OrderBy(p => p.CompletedAt)
                .ThenBy(p => p.Id)
                .ToListAsync(cancellationToken))
            .ToLookup(p => p.AssignmentId);

        foreach (var group in assignments.GroupBy(a => a.ChildId))
        {
            writer.AddChildSection(
                group.Key,
                "assignments",
                group.Select(a => new ExportedAssignment(
                    a.Id,
                    a.QuestId,
                    a.Status,
                    a.CreatedAt,
                    a.CompletedAt,
                    progress[a.Id].Select(p => new ExportedMissionProgress(p.MissionKey, p.CompletedAt)).ToList())).ToList());
        }
    }

    public async Task<int> DeleteRowsAsync(Guid familyId, CancellationToken cancellationToken)
    {
        // Progress first by name; the foreign key to the assignment would cascade it anyway.
        var progress = await db.MissionProgress.IgnoreQueryFilters().Where(p => p.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
        var assignments = await db.QuestAssignments.IgnoreQueryFilters().Where(a => a.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
        return progress + assignments;
    }
}
