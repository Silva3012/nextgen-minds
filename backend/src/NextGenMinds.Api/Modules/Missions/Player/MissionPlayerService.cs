using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Missions.Player;

/// <summary>
/// A child reads their assignment and finishes its missions in order. Every query is limited to the signed-in family by the
/// tenant filter and to the logged-in child here, so another child's assignment is simply not found.
/// </summary>
public sealed partial class MissionPlayerService(
    AppDbContext db,
    ICurrentUser currentUser,
    IQuestMissions questMissions,
    IMissionEvidence missionEvidence,
    IUsageEvents usageEvents,
    TimeProvider timeProvider,
    ILogger<MissionPlayerService> logger)
{
    public async Task<Result<AssignmentView, AssignmentFailure>> GetAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<AssignmentView, AssignmentFailure>.Failure(AssignmentFailure.NoChild);
        }

        var assignment = await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.Id == assignmentId && a.ChildId == childId)
            .Select(a => new { a.QuestId, a.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (assignment is null)
        {
            return Result<AssignmentView, AssignmentFailure>.Failure(AssignmentFailure.AssignmentNotFound);
        }

        var view = await BuildViewAsync(assignmentId, assignment.QuestId, assignment.Status, cancellationToken);
        return view is null
            ? Result<AssignmentView, AssignmentFailure>.Failure(AssignmentFailure.AssignmentNotFound)
            : Result<AssignmentView, AssignmentFailure>.Success(view);
    }

    /// <summary>
    /// The child's Active assignment they worked on most recently (latest finished mission, else the newest assignment),
    /// or success with null when there is none. A failure to read the Quest content counts as "none" so Home never breaks.
    /// </summary>
    public async Task<Result<AssignmentView?, AssignmentFailure>> GetCurrentAsync(CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<AssignmentView?, AssignmentFailure>.Failure(AssignmentFailure.NoChild);
        }

        var candidates = await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.ChildId == childId && a.Status == AssignmentStatus.Active)
            .OrderByDescending(a => db.MissionProgress
                .Where(p => p.AssignmentId == a.Id)
                .Max(p => (DateTimeOffset?)p.CompletedAt) ?? a.CreatedAt)
            .ThenByDescending(a => a.CreatedAt)
            .ThenBy(a => a.Id)
            .Select(a => new { a.Id, a.QuestId, a.Status })
            .Take(5)
            .ToListAsync(cancellationToken);

        // The newest readable one. Unreadable Quests are skipped (and logged) rather than hiding the child's other work.
        foreach (var candidate in candidates)
        {
            var view = await BuildViewAsync(candidate.Id, candidate.QuestId, candidate.Status, cancellationToken);
            if (view is not null)
            {
                return Result<AssignmentView?, AssignmentFailure>.Success(view);
            }
        }

        return Result<AssignmentView?, AssignmentFailure>.Success(null);
    }

    /// <summary>The child's assignment for a Quest, for the project page's Start button.</summary>
    public async Task<Result<AssignmentLookup, AssignmentFailure>> FindByQuestAsync(Guid questId, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<AssignmentLookup, AssignmentFailure>.Failure(AssignmentFailure.NoChild);
        }

        var assignmentId = await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.QuestId == questId && a.ChildId == childId)
            .Select(a => (Guid?)a.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return assignmentId is { } id
            ? Result<AssignmentLookup, AssignmentFailure>.Success(new AssignmentLookup(id))
            : Result<AssignmentLookup, AssignmentFailure>.Failure(AssignmentFailure.AssignmentNotFound);
    }

    /// <summary>
    /// Finishes a mission. Only the next unfinished one can be finished; finishing one that is already finished does
    /// nothing and succeeds. A mission that is about to be finished needs evidence (409 evidence_required). The insert and,
    /// after the last mission, the Completed status are one transaction.
    /// </summary>
    public async Task<Result<Guid, AssignmentFailure>> CompleteAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<Guid, AssignmentFailure>.Failure(AssignmentFailure.NoChild);
        }

        var assignment = await db.QuestAssignments
            .AsNoTracking()
            .Where(a => a.Id == assignmentId && a.ChildId == childId)
            .Select(a => new { a.FamilyId, a.QuestId })
            .FirstOrDefaultAsync(cancellationToken);
        if (assignment is null)
        {
            return Result<Guid, AssignmentFailure>.Failure(AssignmentFailure.AssignmentNotFound);
        }

        var content = await questMissions.GetAsync(assignment.QuestId, cancellationToken);
        if (content is null)
        {
            return Result<Guid, AssignmentFailure>.Failure(AssignmentFailure.AssignmentNotFound);
        }

        var keys = content.Missions.Select(m => m.Key).ToList();
        if (!keys.Contains(missionKey))
        {
            return Result<Guid, AssignmentFailure>.Failure(AssignmentFailure.MissionNotFound);
        }

        // A user-started transaction is safe only while no retrying execution strategy (EnableRetryOnFailure) is set.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var finished = await FinishedKeysAsync(assignmentId, cancellationToken);
        if (finished.Contains(missionKey))
        {
            return Result<Guid, AssignmentFailure>.Success(assignmentId); // a double tap
        }

        var next = keys.First(k => !finished.Contains(k));
        if (next != missionKey)
        {
            return Result<Guid, AssignmentFailure>.Failure(AssignmentFailure.MissionLocked);
        }

        // Only a mission that is about to be finished needs evidence: a finished one returned above, a locked one before.
        if (!await missionEvidence.HasEvidenceAsync(assignmentId, missionKey, cancellationToken))
        {
            return Result<Guid, AssignmentFailure>.Failure(AssignmentFailure.EvidenceRequired);
        }

        // The unique index is the real guard: when two taps arrive at once, the second waits for the first to commit,
        // inserts nothing and still succeeds. (ON CONFLICT DO NOTHING keeps the transaction usable, unlike a thrown violation.)
        var now = timeProvider.GetUtcNow();
        var inserted = await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO missions."MissionProgress" ("Id", "FamilyId", "AssignmentId", "MissionKey", "CompletedAt")
            VALUES ({Guid.NewGuid()}, {assignment.FamilyId}, {assignmentId}, {missionKey}, {now})
            ON CONFLICT ("AssignmentId", "MissionKey") DO NOTHING
            """,
            cancellationToken);

        if (inserted == 1)
        {
            // Inside the transaction: the event exists exactly when the mission was finished, once (a double tap inserts nothing).
            await usageEvents.RecordAsync(UsageEventKind.MissionFinished, assignment.FamilyId, childId, assignmentId, cancellationToken);
        }

        if (inserted == 1 && finished.Count + 1 == keys.Count)
        {
            var completed = await db.QuestAssignments
                .Where(a => a.Id == assignmentId && a.Status == AssignmentStatus.Active)
                .ExecuteUpdateAsync(
                    set => set
                        .SetProperty(a => a.Status, AssignmentStatus.Completed)
                        .SetProperty(a => a.CompletedAt, now),
                    cancellationToken);
            if (completed == 1)
            {
                // Only the request that actually moved the assignment to Completed records the event.
                await usageEvents.RecordAsync(UsageEventKind.ProjectFinished, assignment.FamilyId, childId, assignmentId, cancellationToken);
            }

            LogCompleted(assignmentId);
        }

        await transaction.CommitAsync(cancellationToken);
        if (inserted == 1)
        {
            LogMissionFinished(assignmentId);
        }

        return Result<Guid, AssignmentFailure>.Success(assignmentId);
    }

    private async Task<AssignmentView?> BuildViewAsync(Guid assignmentId, Guid questId, AssignmentStatus status, CancellationToken cancellationToken)
    {
        var content = await questMissions.GetAsync(questId, cancellationToken);
        if (content is null)
        {
            LogQuestUnavailable(assignmentId);
            return null;
        }

        var finished = await FinishedKeysAsync(assignmentId, cancellationToken);
        return AssignmentViewMapper.ToView(assignmentId, questId, status, content, finished);
    }

    private async Task<HashSet<string>> FinishedKeysAsync(Guid assignmentId, CancellationToken cancellationToken) =>
        [.. await db.MissionProgress
            .AsNoTracking()
            .Where(p => p.AssignmentId == assignmentId)
            .Select(p => p.MissionKey)
            .ToListAsync(cancellationToken)];

    [LoggerMessage(Level = LogLevel.Information, Message = "A mission of assignment {AssignmentId} was finished")]
    private partial void LogMissionFinished(Guid assignmentId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Assignment {AssignmentId} completed")]
    private partial void LogCompleted(Guid assignmentId);

    [LoggerMessage(Level = LogLevel.Error, Message = "The Quest of assignment {AssignmentId} could not be read")]
    private partial void LogQuestUnavailable(Guid assignmentId);
}
