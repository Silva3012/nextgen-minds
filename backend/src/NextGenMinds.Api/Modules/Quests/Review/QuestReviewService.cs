using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Quests.Review;

/// <summary>
/// A child reads a stored Quest and sends it to a parent. Only the child's own Quests exist for them: anyone else's is not found.
/// (Asking for a new idea is <see cref="QuestRequestService.RegenerateAsync"/>, which shares the request limits.)
/// </summary>
public sealed partial class QuestReviewService(
    AppDbContext db,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    QuestParser parser,
    ILogger<QuestReviewService> logger)
{
    public async Task<Result<QuestView, QuestRequestFailure>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<QuestView, QuestRequestFailure>.Failure(QuestRequestFailure.NoChild);
        }

        // The tenant filter limits this to the family; the child filter to the child.
        var stored = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Id == id && q.ChildId == childId)
            .Join(db.QuestRequests, q => q.QuestRequestId, r => r.Id, (q, r) => new
            {
                q.Status,
                q.SchemaVersion,
                q.Content,
                r.Interests,
                r.UsedFreeText,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (stored is null)
        {
            return Result<QuestView, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotFound);
        }

        // Only the pipeline writes this row, after validation. A parse failure here means the row was edited or the
        // schema moved on without a reader for this version (D-023): log the id, never the content.
        var parsed = parser.Parse(stored.Content);
        if (!parsed.IsSuccess)
        {
            LogUnreadable(id, stored.SchemaVersion);
            return Result<QuestView, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotFound);
        }

        return Result<QuestView, QuestRequestFailure>.Success(
            QuestViewMapper.ToView(id, stored.Status, parsed.Value, stored.Interests, stored.UsedFreeText));
    }

    /// <summary>Moves the child's own Draft Quest to AwaitingApproval (success carries its id). The update itself only touches a Draft, so a double tap cannot do it twice.</summary>
    public async Task<Result<Guid, QuestRequestFailure>> SendAsync(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.NoChild);
        }

        var status = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Id == id && q.ChildId == childId)
            .Select(q => (QuestStatus?)q.Status)
            .FirstOrDefaultAsync(cancellationToken);
        if (status is null)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotFound);
        }

        if (!QuestTransitions.CanMove(status.Value, QuestStatus.AwaitingApproval))
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotDraft);
        }

        var sentAt = timeProvider.GetUtcNow();
        var moved = await db.StoredQuests
            .Where(q => q.Id == id && q.ChildId == childId && q.Status == QuestStatus.Draft)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(q => q.Status, QuestStatus.AwaitingApproval)
                    .SetProperty(q => q.SentAt, sentAt),
                cancellationToken);
        if (moved == 0)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotDraft);
        }

        LogSent(id);
        return Result<Guid, QuestRequestFailure>.Success(id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest {QuestId} sent to a parent")]
    private partial void LogSent(Guid questId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Stored Quest {QuestId} (schema {SchemaVersion}) could not be read")]
    private partial void LogUnreadable(Guid questId, int schemaVersion);
}
