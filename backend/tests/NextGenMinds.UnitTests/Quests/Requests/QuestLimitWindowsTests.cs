using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.UnitTests.Quests.Requests;

public sealed class QuestLimitWindowsTests
{
    [Fact]
    public void DayStart_LastSecondOfTheDay_IsThatMidnight()
    {
        var now = new DateTimeOffset(2026, 12, 11, 23, 59, 59, TimeSpan.Zero);

        Assert.Equal(new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero), QuestLimitWindows.DayStart(now));
    }

    [Fact]
    public void DayStart_ExactlyMidnight_IsThatMidnight()
    {
        var now = new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(now, QuestLimitWindows.DayStart(now));
    }

    [Fact]
    public void DayStart_LocalTimeAheadOfUtc_UsesTheUtcDay()
    {
        // 01:30 on the 12th in South Africa (UTC+2) is still 23:30 on the 11th in UTC.
        var now = new DateTimeOffset(2026, 12, 12, 1, 30, 0, TimeSpan.FromHours(2));

        Assert.Equal(new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero), QuestLimitWindows.DayStart(now));
    }

    [Fact]
    public void MonthStart_LastSecondOfTheMonth_IsTheFirst()
    {
        var now = new DateTimeOffset(2026, 12, 31, 23, 59, 59, TimeSpan.Zero);

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), QuestLimitWindows.MonthStart(now));
    }

    [Fact]
    public void NextMonthStart_December_IsJanuaryOfNextYear()
    {
        var now = new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero);

        Assert.Equal(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), QuestLimitWindows.NextMonthStart(now));
    }

    [Fact]
    public void NextMonthStart_LocalTimeAheadOfUtcOnLastDay_UsesTheUtcMonth()
    {
        // 01:00 on 1 January in UTC+2 is 23:00 on 31 December in UTC: still December.
        var now = new DateTimeOffset(2027, 1, 1, 1, 0, 0, TimeSpan.FromHours(2));

        Assert.Equal(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), QuestLimitWindows.NextMonthStart(now));
    }
}
