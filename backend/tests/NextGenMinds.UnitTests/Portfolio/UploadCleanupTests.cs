using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Portfolio;
using NextGenMinds.Api.Modules.Portfolio.Evidence;

namespace NextGenMinds.UnitTests.Portfolio;

/// <summary>D-030: which uploads the sweeper picks (the rest is in the integration tests, against a real database).</summary>
public sealed class UploadCleanupTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void StaleBefore_DefaultOptions_IsOneHourAgo()
    {
        Assert.Equal(_now.AddHours(-1), new UploadCleanupOptions().StaleBefore(_now));
    }

    [Fact]
    public void StaleBefore_ConfiguredAge_IsUsed()
    {
        Assert.Equal(_now.AddMinutes(-90), new UploadCleanupOptions { MaxPendingAgeMinutes = 90 }.StaleBefore(_now));
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, false)] // exactly at the limit is not older than it
    [InlineData(61, true)]
    [InlineData(600, true)]
    public void StaleBefore_UploadOfAGivenAge_IsStaleOnlyWhenOlderThanTheLimit(int ageMinutes, bool stale)
    {
        var createdAt = _now.AddMinutes(-ageMinutes);

        Assert.Equal(stale, createdAt < new UploadCleanupOptions().StaleBefore(_now));
    }

    [Fact]
    public void Defaults_AreHourlyWithAnHourOfGrace()
    {
        var options = new UploadCleanupOptions();

        Assert.Equal(60, options.IntervalMinutes);
        Assert.Equal(60, options.MaxPendingAgeMinutes);
        Assert.True(options.MaxPendingAgeMinutes * 60 > 5 * 60, "must outlive the five-minute upload link");
    }

    [Theory]
    [InlineData("UploadCleanup:IntervalMinutes", "0")]
    [InlineData("UploadCleanup:MaxPendingAgeMinutes", "0")]
    [InlineData("UploadCleanup:BatchSize", "0")]
    public void Options_ZeroValue_FailsValidation(string key, string value)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [key] = value,
            ["ConnectionStrings:Blob"] = "UseDevelopmentStorage=true",
        }).Build();
        using var provider = new ServiceCollection().AddPortfolioModule(configuration).BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<UploadCleanupOptions>>().Value);
    }

    [Fact]
    public async Task Sweeper_AnUnexpectedExceptionInARun_IsLoggedTheLoopKeepsGoingAndStopsOnShutdown()
    {
        // PendingUploadCleanup is not registered, so every run throws InvalidOperationException: a bug-type failure.
        var services = new ServiceCollection().BuildServiceProvider();
        var logger = new CountingLogger();
        using var sweeper = new PendingUploadSweeper(
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new UploadCleanupOptions()),
            new FastTimeProvider(),
            logger);

        await sweeper.StartAsync(CancellationToken.None);
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (logger.Warnings < 2 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20);
        }

        Assert.True(logger.Warnings >= 2, "the loop should survive a failing run and try again");
        Assert.False(sweeper.ExecuteTask!.IsCompleted);
        await sweeper.StopAsync(CancellationToken.None);
        Assert.True(sweeper.ExecuteTask.IsCompletedSuccessfully);
    }

    /// <summary>Fires its timers every 10 ms, whatever period was asked for.</summary>
    private sealed class FastTimeProvider : TimeProvider
    {
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            base.CreateTimer(callback, state, TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10));
    }

    private sealed class CountingLogger : ILogger<PendingUploadSweeper>
    {
        private int _warnings;

        public int Warnings => Volatile.Read(ref _warnings);

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Interlocked.Increment(ref _warnings);
            }
        }
    }

}
