using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>The one place the level thresholds live (D-029): 0-1 Spark, 2-4 Practise, 5-9 Strong, 10+ Expert confirmed missions.</summary>
public static class SkillLevels
{
    public const int PractiseAt = 2;
    public const int StrongAt = 5;
    public const int ExpertAt = 10;

    /// <summary>The four pillars that have levels, in display order. Show has none.</summary>
    public static IReadOnlyList<Pillar> Pillars { get; } = [Pillar.Create, Pillar.Discover, Pillar.Engineer, Pillar.Build];

    public static PillarLevel LevelFor(int confirmedCount) => confirmedCount switch
    {
        >= ExpertAt => PillarLevel.Expert,
        >= StrongAt => PillarLevel.Strong,
        >= PractiseAt => PillarLevel.Practise,
        _ => PillarLevel.Spark,
    };

    /// <summary>The confirmed count that reaches the next level, or null at Expert.</summary>
    public static int? NextLevelAt(int confirmedCount) => LevelFor(confirmedCount) switch
    {
        PillarLevel.Spark => PractiseAt,
        PillarLevel.Practise => StrongAt,
        PillarLevel.Strong => ExpertAt,
        _ => null,
    };
}
