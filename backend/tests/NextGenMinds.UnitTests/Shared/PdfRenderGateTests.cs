using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Portfolio.Pdf;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.UnitTests.Shared;

/// <summary>D-030: at most two PDFs render at once, a few more wait, the rest are refused.</summary>
public sealed class PdfRenderGateTests
{
    private static PdfRenderGate Gate(int slots, int queue, bool enabled = true) =>
        new(Options.Create(new RateLimitOptions { Enabled = enabled, MaxConcurrentPdfRenders = slots, PdfRenderQueueLimit = queue }));

    [Fact]
    public async Task AcquireAsync_UpToTheSlots_IsGrantedAtOnce()
    {
        using var gate = Gate(slots: 2, queue: 3);

        using var first = await gate.AcquireAsync(CancellationToken.None);
        using var second = await gate.AcquireAsync(CancellationToken.None);

        Assert.True(first.IsAcquired);
        Assert.True(second.IsAcquired);
    }

    [Fact]
    public async Task AcquireAsync_AllSlotsTaken_QueuesUpToTheLimitThenRefuses()
    {
        using var gate = Gate(slots: 2, queue: 3);
        using var a = await gate.AcquireAsync(CancellationToken.None);
        using var b = await gate.AcquireAsync(CancellationToken.None);

        var waiting = new List<Task<System.Threading.RateLimiting.RateLimitLease>>();
        for (var i = 0; i < 3; i++)
        {
            waiting.Add(gate.AcquireAsync(CancellationToken.None).AsTask());
        }

        using var refused = await gate.AcquireAsync(CancellationToken.None);

        Assert.All(waiting, task => Assert.False(task.IsCompleted));
        Assert.False(refused.IsAcquired);
    }

    [Fact]
    public async Task AcquireAsync_ASlotIsFreed_TheOldestWaiterGetsIt()
    {
        using var gate = Gate(slots: 1, queue: 2);
        var holder = await gate.AcquireAsync(CancellationToken.None);
        var first = gate.AcquireAsync(CancellationToken.None).AsTask();
        var second = gate.AcquireAsync(CancellationToken.None).AsTask();

        holder.Dispose();

        using var granted = await first.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(granted.IsAcquired);
        Assert.False(second.IsCompleted);
    }

    [Fact]
    public async Task AcquireAsync_NoQueue_RefusesImmediatelyWhenFull()
    {
        using var gate = Gate(slots: 1, queue: 0);
        using var holder = await gate.AcquireAsync(CancellationToken.None);

        using var refused = await gate.AcquireAsync(CancellationToken.None);

        Assert.False(refused.IsAcquired);
    }

    [Fact]
    public async Task AcquireAsync_RateLimitsDisabled_NeverRefuses()
    {
        using var gate = Gate(slots: 1, queue: 0, enabled: false);

        for (var i = 0; i < 20; i++)
        {
            Assert.True((await gate.AcquireAsync(CancellationToken.None)).IsAcquired);
        }
    }

    [Fact]
    public void Options_Defaults_AreTheNumbersOfD030()
    {
        var options = new RateLimitOptions();

        Assert.True(options.Enabled);
        Assert.Equal(10, options.SignIn.PermitLimit);
        Assert.Equal(20, options.PinLogin.PermitLimit);
        Assert.Equal(10, options.QuestRequests.PermitLimit);
        Assert.Equal(5, options.PdfDownloads.PermitLimit);
        Assert.Equal(2, options.MaxConcurrentPdfRenders);
        Assert.All([options.SignIn, options.PinLogin, options.QuestRequests, options.PdfDownloads], w => Assert.Equal(60, w.WindowSeconds));
    }
}
