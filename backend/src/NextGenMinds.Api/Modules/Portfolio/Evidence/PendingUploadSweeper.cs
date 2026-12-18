using System.Data.Common;
using Azure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// Every <see cref="UploadCleanupOptions.IntervalMinutes"/> minutes, removes uploads that were started and never finished.
/// A new DI scope per run. A run that fails on the database or on storage is logged and tried again next time; any other
/// exception is a bug and is allowed to stop the host, where it is noticed.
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
        catch (Exception exception) when (IsExpectedFailure(exception, stoppingToken))
        {
            LogSweepFailed(exception);
        }
    }

    /// <summary>Database, storage and network trouble: the next sweep may well work. Stopping is not a failure.</summary>
    internal static bool IsExpectedFailure(Exception exception, CancellationToken stoppingToken) =>
        !stoppingToken.IsCancellationRequested
        && exception is DbException or DbUpdateException or RequestFailedException or HttpRequestException or IOException or TimeoutException;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Upload sweep failed; it will run again in the next interval")]
    private partial void LogSweepFailed(Exception exception);
}
