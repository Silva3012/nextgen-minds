using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>
/// Seeds the library once when the API starts, in the background, so a problem with a seed file or the database can never keep the
/// API from starting. Does nothing unless <c>LibrarySeed:Enabled</c> is true.
/// </summary>
public sealed partial class LibrarySeedWorker(
    IOptions<LibrarySeedOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<LibrarySeedWorker> logger) : BackgroundService
{
    private const int _attempts = 3;
    private static readonly TimeSpan _retryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        for (var attempt = 1; attempt <= _attempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<QuestLibrarySeeder>().SeedAsync(stoppingToken);
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The database may not be reachable yet. Never stop the host for it.
                LogFailed(attempt, exception);
                await Task.Delay(_retryDelay, stoppingToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Seeding the Quest library failed (attempt {Attempt})")]
    private partial void LogFailed(int attempt, Exception exception);
}
