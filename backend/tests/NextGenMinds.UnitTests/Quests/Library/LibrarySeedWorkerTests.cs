using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Library.Seed;

namespace NextGenMinds.UnitTests.Quests.Library;

public sealed class LibrarySeedWorkerTests
{
    [Fact]
    public async Task Start_WhenSeedingIsOff_NeverTouchesTheDatabase()
    {
        // An empty provider has no AppDbContext or seeder: if the worker tried to seed, it would throw and be retried.
        using var provider = new ServiceCollection().BuildServiceProvider();
        using var worker = new LibrarySeedWorker(
            Options.Create(new LibrarySeedOptions { Enabled = false }),
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<LibrarySeedWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!;

        Assert.True(worker.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public void Options_ByDefault_AreOffWithTheLibrarySeedFolder()
    {
        var options = new LibrarySeedOptions();

        Assert.False(options.Enabled);
        Assert.Equal("library-seed", options.Path);
    }
}
