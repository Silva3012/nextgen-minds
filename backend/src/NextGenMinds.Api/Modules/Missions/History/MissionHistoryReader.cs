using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Missions.History;

/// <summary>
/// Reads progress rows with one query, finished assignments with another, and each distinct Quest once through
/// <see cref="IQuestMissions"/> (never one call per mission).
/// </summary>
public sealed class MissionHistoryReader(AppDbContext db, IQuestMissions questMissions) : IMissionHistory
{
    public Task<MissionHistory> GetForChildAsync(Guid childId, CancellationToken cancellationToken) =>
        ReadAsync(childId, cancellationToken);

    public Task<MissionHistory> GetForFamilyAsync(CancellationToken cancellationToken) =>
        ReadAsync(null, cancellationToken);

    public async Task<IReadOnlyList<ChildProject>> GetProjectsForChildAsync(Guid childId, CancellationToken cancellationToken)
    {
        // The tenant filter limits both queries to the signed-in family; the child filter to one child.
        var assignments = await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.ChildId == childId)
            .Select(a => new { a.Id, a.QuestId, a.Status, a.CreatedAt, a.CompletedAt })
            .ToListAsync(cancellationToken);
        if (assignments.Count == 0)
        {
            return [];
        }

        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var done = (await db.MissionProgress
                .AsNoTracking()
                .Where(p => assignmentIds.Contains(p.AssignmentId))
                .Select(p => new { p.AssignmentId, p.MissionKey, p.CompletedAt })
                .ToListAsync(cancellationToken))
            .ToLookup(p => p.AssignmentId);

        var contents = new Dictionary<Guid, QuestMissionContent>();
        foreach (var questId in assignments.Select(a => a.QuestId).Distinct())
        {
            if (await questMissions.GetAsync(questId, cancellationToken) is { } content)
            {
                contents[questId] = content;
            }
        }

        return [.. assignments
            .Where(a => contents.ContainsKey(a.QuestId))
            .Select(a =>
            {
                var completedAt = done[a.Id].ToDictionary(p => p.MissionKey, p => p.CompletedAt, StringComparer.Ordinal);
                var missions = contents[a.QuestId].Missions
                    .Select(m => new ProjectMission(m.Key, m.Pillar, m.Title, completedAt.TryGetValue(m.Key, out var at) ? at : null))
                    .ToList();
                var lastActivity = missions
                    .Select(m => m.CompletedAt)
                    .Append(a.CompletedAt)
                    .Append(a.CreatedAt)
                    .Max() ?? a.CreatedAt;
                return new ChildProject(
                    a.Id, childId, contents[a.QuestId].Title, a.Status == AssignmentStatus.Completed, a.CreatedAt, lastActivity, missions);
            })
            .OrderByDescending(p => p.LastActivityAt)
            .ThenBy(p => p.AssignmentId)];
    }

    public async Task<MissionRecord?> FindAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken)
    {
        // The tenant filter limits this to the signed-in family.
        var assignment = await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.Id == assignmentId)
            .Select(a => new { a.ChildId, a.QuestId })
            .FirstOrDefaultAsync(cancellationToken);
        if (assignment is null)
        {
            return null;
        }

        var content = await questMissions.GetAsync(assignment.QuestId, cancellationToken);
        var mission = content?.Missions.FirstOrDefault(m => m.Key == missionKey);
        if (content is null || mission is null)
        {
            return null;
        }

        var completedAt = await db.MissionProgress
            .AsNoTracking()
            .Where(p => p.AssignmentId == assignmentId && p.MissionKey == missionKey)
            .Select(p => (DateTimeOffset?)p.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);
        return new MissionRecord(assignmentId, assignment.ChildId, missionKey, mission.Pillar, mission.Title, content.Title, completedAt);
    }

    private async Task<MissionHistory> ReadAsync(Guid? childId, CancellationToken cancellationToken)
    {
        var assignments = db.QuestAssignments.AsNoTracking().Where(a => childId == null || a.ChildId == childId);

        var progress = await db.MissionProgress
            .AsNoTracking()
            .Join(assignments, p => p.AssignmentId, a => a.Id, (p, a) => new { p.AssignmentId, a.ChildId, a.QuestId, p.MissionKey, p.CompletedAt })
            .ToListAsync(cancellationToken);
        var completed = await assignments
            .Where(a => a.Status == AssignmentStatus.Completed && a.CompletedAt != null)
            .Select(a => new { a.Id, a.ChildId, a.QuestId, CompletedAt = a.CompletedAt!.Value })
            .ToListAsync(cancellationToken);
        if (progress.Count == 0 && completed.Count == 0)
        {
            return MissionHistory.Empty;
        }

        var questIds = progress.Select(p => p.QuestId).Concat(completed.Select(a => a.QuestId)).Distinct().ToList();
        var contents = new Dictionary<Guid, QuestMissionContent>();
        foreach (var questId in questIds)
        {
            if (await questMissions.GetAsync(questId, cancellationToken) is { } content)
            {
                contents[questId] = content;
            }
        }

        var missions = new List<FinishedMission>(progress.Count);
        foreach (var row in progress.OrderBy(p => p.CompletedAt).ThenBy(p => p.MissionKey, StringComparer.Ordinal))
        {
            var mission = contents.GetValueOrDefault(row.QuestId)?.Missions.FirstOrDefault(m => m.Key == row.MissionKey);
            if (mission is not null)
            {
                missions.Add(new FinishedMission(
                    row.AssignmentId, row.ChildId, row.QuestId, row.MissionKey, mission.Pillar, mission.Title, contents[row.QuestId].Title, row.CompletedAt));
            }
        }

        var finished = completed
            .Where(a => contents.ContainsKey(a.QuestId))
            .OrderBy(a => a.CompletedAt)
            .Select(a => new FinishedAssignment(
                a.Id, a.ChildId, contents[a.QuestId].Title, [.. contents[a.QuestId].Missions.Select(m => m.Key)], a.CompletedAt))
            .ToList();
        return new MissionHistory(missions, finished);
    }
}
