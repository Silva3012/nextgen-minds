using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Quests.Approval;

/// <summary>
/// A parent sees the projects their children sent and answers each one. Every query is limited to the signed-in family by
/// the tenant filter, so another family's Quest is simply not found.
/// </summary>
public sealed partial class ApprovalService(
    AppDbContext db,
    QuestParser parser,
    IFamilyChildren children,
    IQuestAssignments assignments,
    IUsageEvents usageEvents,
    TimeProvider timeProvider,
    ILogger<ApprovalService> logger)
{
    private const string _unnamedChild = "Your child";

    /// <summary>Every Quest waiting for an answer, newest first.</summary>
    public async Task<IReadOnlyList<PendingApproval>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Status == QuestStatus.AwaitingApproval)
            .OrderByDescending(q => q.SentAt ?? q.CreatedAt)
            .ThenBy(q => q.Id)
            .Select(q => new { q.Id, q.ChildId, q.SchemaVersion, q.Content, SentAt = q.SentAt ?? q.CreatedAt })
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return [];
        }

        var names = await children.GetNamesAsync([.. rows.Select(r => r.ChildId).Distinct()], cancellationToken);

        var cards = new List<PendingApproval>(rows.Count);
        foreach (var row in rows)
        {
            // Only the pipeline writes this row, after validation (D-023). A parent cannot fix an unreadable one:
            // log the id (never the content) and leave it out rather than break the whole list.
            var parsed = parser.Parse(row.Content);
            if (!parsed.IsSuccess)
            {
                LogUnreadable(row.Id, row.SchemaVersion);
                continue;
            }

            cards.Add(ApprovalMapper.ToCard(
                row.Id,
                row.ChildId,
                names.GetValueOrDefault(row.ChildId, _unnamedChild),
                parsed.Value,
                row.SentAt));
        }

        return cards;
    }

    /// <summary>AwaitingApproval to Approved, and the child's assignment, in one transaction.</summary>
    public async Task<Result<Guid, ApprovalFailure>> ApproveAsync(Guid questId, CancellationToken cancellationToken)
    {
        var current = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Id == questId)
            .Select(q => new { q.FamilyId, q.ChildId, q.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (current is null)
        {
            return Result<Guid, ApprovalFailure>.Failure(ApprovalFailure.NotFound);
        }

        if (!QuestTransitions.CanMove(current.Status, QuestStatus.Approved))
        {
            return Result<Guid, ApprovalFailure>.Failure(ApprovalFailure.NotAwaitingApproval);
        }

        // A user-started transaction is safe only while no retrying execution strategy (EnableRetryOnFailure) is set.
        // If one is added, wrap this in db.Database.CreateExecutionStrategy().ExecuteAsync(...).
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // The predicate is the real guard: when two parents answer at once, the second waits for the first to commit,
        // sees a Quest that is no longer awaiting approval, changes nothing and gets a 409.
        var moved = await SetStatusAsync(questId, QuestStatus.Approved, cancellationToken);
        if (moved == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<Guid, ApprovalFailure>.Failure(ApprovalFailure.NotAwaitingApproval);
        }

        await assignments.CreateAsync(questId, current.ChildId, cancellationToken);
        await usageEvents.RecordAsync(UsageEventKind.QuestApproved, current.FamilyId, current.ChildId, questId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        LogAnswered(questId, QuestStatus.Approved);
        return Result<Guid, ApprovalFailure>.Success(questId);
    }

    /// <summary>AwaitingApproval to Rejected. No assignment.</summary>
    public async Task<Result<Guid, ApprovalFailure>> RejectAsync(Guid questId, CancellationToken cancellationToken)
    {
        var current = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Id == questId)
            .Select(q => new { q.FamilyId, q.ChildId, q.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (current is null)
        {
            return Result<Guid, ApprovalFailure>.Failure(ApprovalFailure.NotFound);
        }

        if (!QuestTransitions.CanMove(current.Status, QuestStatus.Rejected))
        {
            return Result<Guid, ApprovalFailure>.Failure(ApprovalFailure.NotAwaitingApproval);
        }

        // The answer and its usage event commit together or not at all.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var moved = await SetStatusAsync(questId, QuestStatus.Rejected, cancellationToken);
        if (moved == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<Guid, ApprovalFailure>.Failure(ApprovalFailure.NotAwaitingApproval);
        }

        await usageEvents.RecordAsync(UsageEventKind.QuestRejected, current.FamilyId, current.ChildId, questId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        LogAnswered(questId, QuestStatus.Rejected);
        return Result<Guid, ApprovalFailure>.Success(questId);
    }

    private Task<int> SetStatusAsync(Guid questId, QuestStatus to, CancellationToken cancellationToken)
    {
        var approvedAt = to == QuestStatus.Approved ? timeProvider.GetUtcNow() : (DateTimeOffset?)null;
        return db.StoredQuests
            .Where(q => q.Id == questId && q.Status == QuestStatus.AwaitingApproval)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(q => q.Status, to)
                    .SetProperty(q => q.ApprovedAt, approvedAt),
                cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest {QuestId} answered by a parent: {Status}")]
    private partial void LogAnswered(Guid questId, QuestStatus status);

    [LoggerMessage(Level = LogLevel.Error, Message = "Stored Quest {QuestId} (schema {SchemaVersion}) could not be read")]
    private partial void LogUnreadable(Guid questId, int schemaVersion);
}
