using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// A child asks for a Quest and checks on it. Checks run in the order: the request itself, the child's daily limit,
/// the family's daily limit, the month's cost cap. Only then is the request saved and queued. No AI call happens here.
/// </summary>
public sealed partial class QuestRequestService(
    AppDbContext db,
    ICurrentUser currentUser,
    QuestRequestValidator validator,
    IAiSpendReader spendReader,
    IQuestJobDispatcher queue,
    DailyRequestLimit dailyLimit,
    IOptions<QuestLimitsOptions> limits,
    TimeProvider timeProvider,
    ILogger<QuestRequestService> logger)
{
    public const string FailureMessage = "We couldn't make your project this time. Please try again.";

    public Task<Result<Guid, QuestRequestFailure>> CreateAsync(
        CreateQuestRequest request,
        CancellationToken cancellationToken) =>
        EnqueueAsync(request, replacesQuestId: null, cancellationToken);

    /// <summary>
    /// "Give me a new idea": a new request with the same inputs as the one that made this Quest. It goes through the same
    /// checks and counts toward the same limits as any request. The old Quest becomes Replaced only once the new request is saved.
    /// </summary>
    public async Task<Result<Guid, QuestRequestFailure>> RegenerateAsync(Guid questId, CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.NoChild);
        }

        // The tenant filter limits this to the family; the child filter to the child.
        var original = await db.StoredQuests
            .AsNoTracking()
            .Where(q => q.Id == questId && q.ChildId == childId)
            .Join(db.QuestRequests, q => q.QuestRequestId, r => r.Id, (q, r) => new { q.Status, Request = r })
            .Select(x => new
            {
                x.Status,
                x.Request.Interests,
                x.Request.NoticedText,
                x.Request.Sessions,
                x.Request.MinutesPerSession,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (original is null)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotFound);
        }

        if (!QuestTransitions.CanMove(original.Status, QuestStatus.Replaced))
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotDraft);
        }

        var again = new CreateQuestRequest(original.Interests, original.NoticedText, original.Sessions, original.MinutesPerSession);
        return await EnqueueAsync(again, questId, cancellationToken);
    }

    private async Task<Result<Guid, QuestRequestFailure>> EnqueueAsync(
        CreateQuestRequest request,
        Guid? replacesQuestId,
        CancellationToken cancellationToken)
    {
        if (currentUser is not { FamilyId: { } familyId, ChildId: { } childId })
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.NoChild);
        }

        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.Invalid(validation));
        }

        var now = timeProvider.GetUtcNow();
        switch (await dailyLimit.CheckAsync(familyId, childId, now, cancellationToken))
        {
            case DailyLimitStatus.ChildReached:
                return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.DailyLimit);
            case DailyLimitStatus.FamilyReached:
                return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.FamilyDailyLimit);
        }

        var spent = await spendReader.GetTotalCostUsdAsync(
            QuestLimitWindows.MonthStart(now),
            QuestLimitWindows.NextMonthStart(now),
            cancellationToken);
        if (spent >= limits.Value.MonthlyCostCapUsd)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.MonthlyCap);
        }

        var noticed = string.IsNullOrWhiteSpace(request.Noticed) ? null : request.Noticed.Trim();
        var record = new QuestRequestRecord
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            ChildId = childId,
            Interests = [.. request.Interests ?? []],
            NoticedText = noticed,
            UsedFreeText = noticed is not null,
            Sessions = request.Sessions,
            MinutesPerSession = request.MinutesPerSession,
            Status = QuestRequestStatus.Queued,
            CreatedAt = now,
            UpdatedAt = now,
        };

        if (replacesQuestId is { } oldQuestId)
        {
            if (!await SaveAndReplaceAsync(record, oldQuestId, childId, cancellationToken))
            {
                return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.QuestNotDraft);
            }
        }
        else
        {
            db.QuestRequests.Add(record);
            await db.SaveChangesAsync(cancellationToken);
        }

        queue.Enqueue(record.Id);
        LogQueued(record.Id);
        return Result<Guid, QuestRequestFailure>.Success(record.Id);
    }

    /// <summary>
    /// Saves the new request and marks the old Quest Replaced in one transaction. The update only touches a Draft, so two taps
    /// at once cannot both win: the second finds no Draft, rolls back its request and reports it.
    /// </summary>
    private async Task<bool> SaveAndReplaceAsync(
        QuestRequestRecord record,
        Guid oldQuestId,
        Guid childId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.QuestRequests.Add(record);
        await db.SaveChangesAsync(cancellationToken);

        var replaced = await db.StoredQuests
            .Where(q => q.Id == oldQuestId && q.ChildId == childId && q.Status == QuestStatus.Draft)
            .ExecuteUpdateAsync(set => set.SetProperty(q => q.Status, QuestStatus.Replaced), cancellationToken);
        if (replaced == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    /// <summary>The status of one of the logged-in child's own requests. Anyone else's request is simply not found.</summary>
    public async Task<Result<QuestRequestStatusResponse, QuestRequestFailure>> GetStatusAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<QuestRequestStatusResponse, QuestRequestFailure>.Failure(QuestRequestFailure.NoChild);
        }

        // The tenant filter limits this to the family; the child filter to the child.
        var record = await db.QuestRequests
            .AsNoTracking()
            .Where(r => r.Id == id && r.ChildId == childId)
            .Select(r => new { r.Id, r.Status, r.QuestId })
            .FirstOrDefaultAsync(cancellationToken);
        if (record is null)
        {
            return Result<QuestRequestStatusResponse, QuestRequestFailure>.Failure(QuestRequestFailure.NotFound);
        }

        return Result<QuestRequestStatusResponse, QuestRequestFailure>.Success(new QuestRequestStatusResponse(
            record.Id,
            record.Status,
            record.Status == QuestRequestStatus.Ready ? record.QuestId : null,
            record.Status == QuestRequestStatus.Failed ? FailureMessage : null));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest request {QuestRequestId} queued")]
    private partial void LogQueued(Guid questRequestId);
}
