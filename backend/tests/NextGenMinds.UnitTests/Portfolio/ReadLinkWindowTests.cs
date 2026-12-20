using NextGenMinds.Api.Modules.Portfolio.Storage;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class ReadLinkWindowTests
{
    private static readonly DateTimeOffset _windowStart = new(2026, 12, 20, 10, 5, 0, TimeSpan.Zero);

    [Fact]
    public void ExpiresAt_TwoTimesInTheSameWindow_ReturnsTheSameExpiry()
    {
        var early = ReadLinkWindow.ExpiresAt(_windowStart.AddSeconds(1));
        var late = ReadLinkWindow.ExpiresAt(_windowStart.AddMinutes(4).AddSeconds(59));

        Assert.Equal(early, late);
    }

    [Fact]
    public void ExpiresAt_StartOfWindow_LastsTenMinutes()
    {
        Assert.Equal(_windowStart.AddMinutes(10), ReadLinkWindow.ExpiresAt(_windowStart));
    }

    [Fact]
    public void ExpiresAt_LastMomentOfWindow_StillLeavesFiveMinutes()
    {
        var now = _windowStart.AddMinutes(5).AddTicks(-1);

        Assert.True(ReadLinkWindow.ExpiresAt(now) - now >= TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void ExpiresAt_NonUtcOffset_UsesTheSameWindowAsUtc()
    {
        var southAfrica = _windowStart.AddMinutes(2).ToOffset(TimeSpan.FromHours(2));

        Assert.Equal(_windowStart.AddMinutes(10), ReadLinkWindow.ExpiresAt(southAfrica));
    }

    [Fact]
    public void ExpiresAt_AnyTime_HoldsWholeSeconds()
    {
        var expiry = ReadLinkWindow.ExpiresAt(_windowStart.AddTicks(123_456_789));

        Assert.Equal(0, expiry.Ticks % TimeSpan.TicksPerSecond);
    }
}
