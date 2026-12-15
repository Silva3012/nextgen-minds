using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Modules.Quests.Ratings;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Missions;

/// <summary>Answers Quests' question "which projects are finished?" from the assignments. The tenant filter limits it to the signed-in family.</summary>
public sealed class FinishedProjects(AppDbContext db) : IFinishedProjects
{
    public async Task<IReadOnlyList<FinishedProject>> ListAsync(CancellationToken cancellationToken) =>
        await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.Status == AssignmentStatus.Completed && a.CompletedAt != null)
            .Select(a => new FinishedProject(a.QuestId, a.ChildId, a.CompletedAt!.Value))
            .ToListAsync(cancellationToken);

    public Task<DateTimeOffset?> FinishedAtAsync(Guid questId, CancellationToken cancellationToken) =>
        db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.QuestId == questId && a.Status == AssignmentStatus.Completed)
            .Select(a => a.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);
}
