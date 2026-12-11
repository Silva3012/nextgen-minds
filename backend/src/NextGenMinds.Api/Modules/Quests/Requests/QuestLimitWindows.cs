namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>The UTC day and month a limit counts in.</summary>
public static class QuestLimitWindows
{
    /// <summary>00:00 UTC of the day <paramref name="now"/> falls in.</summary>
    public static DateTimeOffset DayStart(DateTimeOffset now)
    {
        var utc = now.UtcDateTime;
        return new DateTimeOffset(utc.Year, utc.Month, utc.Day, 0, 0, 0, TimeSpan.Zero);
    }

    /// <summary>00:00 UTC on the first of the month <paramref name="now"/> falls in.</summary>
    public static DateTimeOffset MonthStart(DateTimeOffset now)
    {
        var utc = now.UtcDateTime;
        return new DateTimeOffset(utc.Year, utc.Month, 1, 0, 0, 0, TimeSpan.Zero);
    }

    /// <summary>00:00 UTC on the first of the next month.</summary>
    public static DateTimeOffset NextMonthStart(DateTimeOffset now) => MonthStart(now).AddMonths(1);
}
