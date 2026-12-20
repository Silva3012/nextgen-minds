using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// Runs one queued request: marks it Generating, calls the pipeline once, then stores the Quest (Ready) or the failure code (Failed).
/// The pipeline already makes up to <see cref="QuestGenerationPipeline.MaxAttempts"/> attempts, so a failed run is not retried here.
/// Runs outside any HTTP request, so there is no signed-in family: it reads with the tenant filter off and takes the family
/// from the request itself.
/// </summary>
public sealed partial class QuestRequestProcessor(
    AppDbContext db,
    IQuestGenerationPipeline pipeline,
    IUsageEvents usageEvents,
    IQuestCostReporter costReporter,
    TimeProvider timeProvider,
    ILogger<QuestRequestProcessor> logger)
{
    public async Task ProcessAsync(Guid questRequestId, CancellationToken cancellationToken)
    {
        var record = await db.QuestRequests.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == questRequestId, cancellationToken);
        if (record is not { Status: QuestRequestStatus.Queued })
        {
            // Already done, or being done: the same id can be queued twice around a restart.
            return;
        }

        try
        {
            await RunAsync(record, cancellationToken);
        }
        catch (FamilyNoLongerExistsException)
        {
            // The family was deleted while the pipeline ran and the save guard refused the Quest (S5.2). Nothing was stored.
            LogRequestGone(record.Id);
        }
        catch (DbUpdateException)
        {
            // The family may have been deleted while the pipeline ran (S5.2, D-031): its request row is gone, so the Quest cannot
            // be stored (the foreign key refuses it, and the same save rolls back its usage event). That is not a crash: note the id
            // and move on. Anything else is a real failure and goes to the worker's job boundary.
            if (await RequestExistsAsync(record.Id, cancellationToken))
            {
                throw;
            }

            LogRequestGone(record.Id);
        }
    }

    private async Task RunAsync(QuestRequestRecord record, CancellationToken cancellationToken)
    {
        // Read-then-save claim: safe only while one API instance runs the worker (D-019, maxReplicas 1).
        // Make it an atomic conditional update before scaling out.
        record.Status = QuestRequestStatus.Generating;
        record.UpdatedAt = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);

        // The AI calls of this request (retries and safety review included) are logged against its id, so the cost adds up.
        Result<Quest, QuestGenerationFailure> result;
        using (AiCallCorrelation.ForQuestRequest(record.Id))
        {
            result = await pipeline.GenerateAsync(ToPipelineRequest(record), cancellationToken);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            // The app is stopping. Leave it Generating: the next start puts it back in the queue.
            return;
        }

        var now = timeProvider.GetUtcNow();
        if (result.IsSuccess)
        {
            var quest = new StoredQuest
            {
                Id = Guid.NewGuid(),
                FamilyId = record.FamilyId,
                ChildId = record.ChildId,
                QuestRequestId = record.Id,
                Status = QuestStatus.Draft,
                AgeBand = result.Value.AgeBand,
                Interests = [.. result.Value.Interests],
                SchemaVersion = result.Value.SchemaVersion,
                Content = JsonSerializer.Serialize(result.Value, QuestJson.Options),
                CreatedAt = now,
            };
            db.StoredQuests.Add(quest);
            record.Status = QuestRequestStatus.Ready;
            record.QuestId = quest.Id;
            record.UpdatedAt = now;

            // Saves the Quest, the request's new status and the event together (see IUsageEvents).
            await usageEvents.RecordAsync(UsageEventKind.QuestGenerated, record.FamilyId, record.ChildId, quest.Id, cancellationToken);
            LogReady(record.Id);
            await costReporter.ReportAsync(record.Id, quest.Id, cancellationToken);
        }
        else
        {
            record.Status = QuestRequestStatus.Failed;
            record.FailureCode = result.Error.Code;
            record.UpdatedAt = now;
            await db.SaveChangesAsync(cancellationToken);
            LogFailed(record.Id, result.Error.Code);
            await costReporter.ReportAsync(record.Id, null, cancellationToken);
        }
    }

    private async Task<bool> RequestExistsAsync(Guid questRequestId, CancellationToken cancellationToken)
    {
        // The failed save left the change tracker dirty; this read does not use it.
        return await db.QuestRequests.IgnoreQueryFilters().AsNoTracking().AnyAsync(r => r.Id == questRequestId, cancellationToken);
    }

    /// <summary>Marks a request Failed after an unexpected error, unless it already finished.</summary>
    public async Task MarkUnexpectedFailureAsync(Guid questRequestId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await db.QuestRequests
            .IgnoreQueryFilters()
            .Where(r => r.Id == questRequestId && r.Status != QuestRequestStatus.Ready && r.Status != QuestRequestStatus.Failed)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(r => r.Status, QuestRequestStatus.Failed)
                    .SetProperty(r => r.FailureCode, QuestRequestErrorCodes.Unexpected)
                    .SetProperty(r => r.UpdatedAt, now),
                cancellationToken);
    }

    /// <summary>
    /// What the pipeline gets: display words for the picked keys, then the child's own words. It holds no child name or id.
    /// </summary>
    private static QuestRequest ToPipelineRequest(QuestRequestRecord record)
    {
        var interests = record.Interests.Select(QuestInterests.DisplayWord).ToList();
        if (record.NoticedText is not null)
        {
            interests.Add(record.NoticedText);
        }

        return new QuestRequest(interests, record.Sessions, record.MinutesPerSession);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest request {QuestRequestId} no longer exists (its family was deleted); nothing was stored")]
    private partial void LogRequestGone(Guid questRequestId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest request {QuestRequestId} is ready")]
    private partial void LogReady(Guid questRequestId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Quest request {QuestRequestId} failed with {Code}")]
    private partial void LogFailed(Guid questRequestId, string code);
}
