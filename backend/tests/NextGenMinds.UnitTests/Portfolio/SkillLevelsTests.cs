using NextGenMinds.Api.Modules.Portfolio.Progress;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class SkillLevelsTests
{
    [Theory]
    [InlineData(0, PillarLevel.Spark)]
    [InlineData(1, PillarLevel.Spark)]
    [InlineData(2, PillarLevel.Practise)]
    [InlineData(4, PillarLevel.Practise)]
    [InlineData(5, PillarLevel.Strong)]
    [InlineData(9, PillarLevel.Strong)]
    [InlineData(10, PillarLevel.Expert)]
    [InlineData(40, PillarLevel.Expert)]
    public void LevelFor_ConfirmedCount_GivesTheLevel(int count, PillarLevel expected) =>
        Assert.Equal(expected, SkillLevels.LevelFor(count));

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(2, 5)]
    [InlineData(4, 5)]
    [InlineData(5, 10)]
    [InlineData(9, 10)]
    [InlineData(10, null)]
    public void NextLevelAt_ConfirmedCount_GivesTheNextThreshold(int count, int? expected) =>
        Assert.Equal(expected, SkillLevels.NextLevelAt(count));
}
