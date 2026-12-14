using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Missions.Player;

public sealed class MissionLookup(AppDbContext db, ICurrentUser currentUser, IQuestMissions questMissions) : IMissionLookup
{
    public async Task<MissionPosition?> FindAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return null;
        }

        var assignment = await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.Id == assignmentId && a.ChildId == childId)
            .Select(a => new { a.QuestId, a.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (assignment is null)
        {
            return null;
        }

        var content = await questMissions.GetAsync(assignment.QuestId, cancellationToken);
        var keys = content?.Missions.Select(m => m.Key).ToList();
        var index = keys?.IndexOf(missionKey) ?? -1;
        if (keys is null || index < 0)
        {
            return null;
        }

        var finished = (await db.MissionProgress
            .AsNoTracking()
            .Where(p => p.AssignmentId == assignmentId)
            .Select(p => p.MissionKey)
            .ToListAsync(cancellationToken)).ToHashSet();
        var state = MissionStates.Compute(keys, finished)[index];
        return new MissionPosition(assignmentId, childId, assignment.Status == AssignmentStatus.Active, state);
    }
}
