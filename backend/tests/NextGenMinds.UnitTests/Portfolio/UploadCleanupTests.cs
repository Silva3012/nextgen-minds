using System.Data.Common;
using Azure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
    public void IsExpectedFailure_DatabaseStorageAndNetworkTrouble_IsSurvivable()
    {
        Exception[] survivable =
        [
            new TestDbException(),
            new RequestFailedException("storage is down"),
            new HttpRequestException("no route"),
            new IOException("reset"),
            new TimeoutException(),
        ];

        Assert.All(survivable, exception => Assert.True(PendingUploadSweeper.IsExpectedFailure(exception, CancellationToken.None)));
    }

    [Fact]
    public void IsExpectedFailure_ABugOrAStoppingHost_IsNotSwallowed()
    {
        using var stopping = new CancellationTokenSource();
        stopping.Cancel();

        Assert.False(PendingUploadSweeper.IsExpectedFailure(new ArgumentNullException("x"), CancellationToken.None));
        Assert.False(PendingUploadSweeper.IsExpectedFailure(new InvalidOperationException(), CancellationToken.None));
        Assert.False(PendingUploadSweeper.IsExpectedFailure(new TestDbException(), stopping.Token));
    }

    private sealed class TestDbException : DbException;
}
