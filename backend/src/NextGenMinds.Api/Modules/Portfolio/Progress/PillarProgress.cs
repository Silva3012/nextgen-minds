using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>One pillar's level, how many confirmed missions it rests on, and how many it takes to reach the next level (null at Expert).</summary>
public sealed record PillarProgress(Pillar Pillar, PillarLevel Level, int ConfirmedCount, int? NextLevelAt);
