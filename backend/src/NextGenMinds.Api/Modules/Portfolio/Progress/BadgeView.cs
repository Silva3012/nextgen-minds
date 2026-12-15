using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>
/// A badge a child has earned. <c>Key</c> is unique per child: <c>first-mission</c>, <c>quest-stamp-{assignmentId}</c> or
/// <c>pillar-practise-{pillar}</c>. <c>Pillar</c> is set for pillar badges; <c>QuestTitle</c> for a Quest stamp.
/// </summary>
public sealed record BadgeView(string Key, string Title, Pillar? Pillar, string? QuestTitle, DateTimeOffset EarnedAt);
