using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// Makes Quests in the background (D-004): one job at a time, each in its own DI scope. On start it puts unfinished
/// requests back in the queue. A failing job is logged by id and never stops the worker.
/// </summary>
public sealed partial class QuestGenerationWorker(
    QuestJobChannel queue,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<QuestGenerationWorker> logger) : BackgroundService
{
    private const int _requeueAttempts = 5;
    private static readonly TimeSpan _requeueDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RequeueUnfinishedAsync(stoppingToken);

        await foreach (var questRequestId in queue.Reader.ReadAllAsync(stoppingToken))
        {
            await RunJobAsync(questRequestId, stoppingToken);
        }
    }

    private async Task RequeueUnfinishedAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= _requeueAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = timeProvider.GetUtcNow();

                // A request that was Generating when the app stopped never finished: start it again.
                await db.QuestRequests
                    .IgnoreQueryFilters()
                    .Where(r => r.Status == QuestRequestStatus.Generating)
                    .ExecuteUpdateAsync(
                        set => set.SetProperty(r => r.Status, QuestRequestStatus.Queued).SetProperty(r => r.UpdatedAt, now),
                        stoppingToken);

                var ids = await db.QuestRequests
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(r => r.Status == QuestRequestStatus.Queued)
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => r.Id)
                    .ToListAsync(stoppingToken);
                foreach (var id in ids)
                {
                    queue.Enqueue(id);
                }

                LogRequeued(ids.Count);
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The database may not be ready yet (or this host runs without a migrated one). Never stop the host for it.
                LogRequeueFailed(attempt, exception);
                await DelayAsync(stoppingToken);
            }
        }

        if (!stoppingToken.IsCancellationRequested)
        {
            LogRequeueGaveUp(_requeueAttempts);
        }
    }

    private async Task DelayAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(_requeueDelay, timeProvider, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Stopping: the loop ends on the next check.
        }
    }

    private async Task RunJobAsync(Guid questRequestId, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<QuestRequestProcessor>().ProcessAsync(questRequestId, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Stopping: the request stays Generating and is queued again on the next start.
        }
        catch (Exception exception)
        {
            // The one place that must catch everything: a bad job may not stop the worker for the jobs behind it.
            LogJobCrashed(questRequestId, exception);
            await MarkFailedAsync(questRequestId, stoppingToken);
            await ReportCostAsync(questRequestId, stoppingToken);
        }
    }

    private async Task MarkFailedAsync(Guid questRequestId, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<QuestRequestProcessor>()
                .MarkUnexpectedFailureAsync(questRequestId, stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogJobCrashed(questRequestId, exception);
        }
    }

    /// <summary>A crashed request may still have made paid AI calls: log what it cost so the number is not lost.</summary>
    private async Task ReportCostAsync(Guid questRequestId, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IQuestCostReporter>().ReportAsync(questRequestId, null, stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogJobCrashed(questRequestId, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} unfinished Quest requests put back in the queue")]
    private partial void LogRequeued(int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not requeue Quest requests (attempt {Attempt})")]
    private partial void LogRequeueFailed(int attempt, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Gave up requeueing unfinished Quest requests after {Attempts} attempts; they wait for the next restart")]
    private partial void LogRequeueGaveUp(int attempts);

    [LoggerMessage(Level = LogLevel.Error, Message = "Quest request {QuestRequestId} crashed")]
    private partial void LogJobCrashed(Guid questRequestId, Exception exception);
}
