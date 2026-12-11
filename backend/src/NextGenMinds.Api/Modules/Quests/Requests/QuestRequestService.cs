using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// A child asks for a Quest and checks on it. Checks run in the order: the request itself, the child's daily limit,
/// the month's cost cap. Only then is the request saved and queued. No AI call happens here.
/// </summary>
public sealed partial class QuestRequestService(
    AppDbContext db,
    ICurrentUser currentUser,
    QuestRequestValidator validator,
    IAiSpendReader spendReader,
    IQuestJobDispatcher queue,
    IOptions<QuestLimitsOptions> limits,
    TimeProvider timeProvider,
    ILogger<QuestRequestService> logger)
{
    public const string FailureMessage = "We couldn't make your project this time. Please try again.";

    public async Task<Result<Guid, QuestRequestFailure>> CreateAsync(
        CreateQuestRequest request,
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
        var today = QuestLimitWindows.DayStart(now);
        var askedToday = await db.QuestRequests
            .AsNoTracking()
            .CountAsync(r => r.ChildId == childId && r.CreatedAt >= today, cancellationToken);
        if (askedToday >= limits.Value.RequestsPerChildPerDay)
        {
            return Result<Guid, QuestRequestFailure>.Failure(QuestRequestFailure.DailyLimit);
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
        db.QuestRequests.Add(record);
        await db.SaveChangesAsync(cancellationToken);

        queue.Enqueue(record.Id);
        LogQueued(record.Id);
        return Result<Guid, QuestRequestFailure>.Success(record.Id);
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
