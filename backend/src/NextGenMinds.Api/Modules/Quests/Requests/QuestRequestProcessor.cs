using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Persistence;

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

        // Read-then-save claim: safe only while one API instance runs the worker (D-019, maxReplicas 1).
        // Make it an atomic conditional update before scaling out.
        record.Status = QuestRequestStatus.Generating;
        record.UpdatedAt = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);

        var result = await pipeline.GenerateAsync(ToPipelineRequest(record), cancellationToken);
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
            LogReady(record.Id);
        }
        else
        {
            record.Status = QuestRequestStatus.Failed;
            record.FailureCode = result.Error.Code;
            LogFailed(record.Id, result.Error.Code);
        }

        record.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest request {QuestRequestId} is ready")]
    private partial void LogReady(Guid questRequestId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Quest request {QuestRequestId} failed with {Code}")]
    private partial void LogFailed(Guid questRequestId, string code);
}
