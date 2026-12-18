using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.UnitTests.Quests.Requests;

/// <summary>D-024 and D-030: the per-child limit (5) and the per-family limit (10) a day.</summary>
public sealed class DailyLimitRuleTests
{
    [Theory]
    [InlineData(0, 0, DailyLimitStatus.Open)]
    [InlineData(4, 4, DailyLimitStatus.Open)]
    [InlineData(4, 9, DailyLimitStatus.Open)]
    [InlineData(5, 5, DailyLimitStatus.ChildReached)]
    [InlineData(6, 6, DailyLimitStatus.ChildReached)]
    [InlineData(0, 10, DailyLimitStatus.FamilyReached)]
    [InlineData(3, 11, DailyLimitStatus.FamilyReached)]
    public void Evaluate_ChildLimit5FamilyLimit10_ReportsTheLimitReached(int child, int family, DailyLimitStatus expected)
    {
        Assert.Equal(expected, DailyLimitRule.Evaluate(child, family, perChildLimit: 5, perFamilyLimit: 10));
    }

    [Fact]
    public void Evaluate_BothReached_ReportsTheChildLimitFirst()
    {
        Assert.Equal(DailyLimitStatus.ChildReached, DailyLimitRule.Evaluate(5, 10, 5, 10));
    }

    [Fact]
    public void Evaluate_FamilyLimitLowerThanChildLimit_StillStopsTheFamily()
    {
        Assert.Equal(DailyLimitStatus.FamilyReached, DailyLimitRule.Evaluate(1, 2, perChildLimit: 5, perFamilyLimit: 2));
    }

    [Fact]
    public void Options_Defaults_AreFivePerChildTenPerFamily()
    {
        var options = new QuestLimitsOptions();

        Assert.Equal(5, options.RequestsPerChildPerDay);
        Assert.Equal(10, options.RequestsPerFamilyPerDay);
    }

    [Fact]
    public void ErrorCodes_FamilyLimit_IsAStableDistinctCode()
    {
        Assert.Equal("family_daily_limit_reached", QuestRequestErrorCodes.FamilyDailyLimitReached);
        Assert.NotEqual(QuestRequestErrorCodes.DailyLimitReached, QuestRequestErrorCodes.FamilyDailyLimitReached);
    }
}
