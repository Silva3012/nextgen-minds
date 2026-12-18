using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// Every <see cref="UploadCleanupOptions.IntervalMinutes"/> minutes, removes uploads that were started and never finished.
/// A new DI scope per run. A run that fails for any reason is logged (exception type only) and tried again next
/// interval; the loop stays alive, as in <c>QuestGenerationWorker</c>. Only shutdown ends it.
/// </summary>
public sealed partial class PendingUploadSweeper(
    IServiceScopeFactory scopeFactory,
    IOptions<UploadCleanupOptions> options,
    TimeProvider timeProvider,
    ILogger<PendingUploadSweeper> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.Value.IntervalMinutes), timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Stopping.
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<PendingUploadCleanup>().RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw; // Stopping: ExecuteAsync ends the loop.
        }
        catch (Exception exception)
        {
            // The job boundary of a background worker, the same kind of boundary as the global exception handler: a bad sweep
            // may not stop the host. Log the type only, never the message (it may carry connection strings or file names).
            LogSweepFailed(exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Upload sweep failed ({ExceptionType}); it will run again in the next interval")]
    private partial void LogSweepFailed(string exceptionType);
}
