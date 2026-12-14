namespace NextGenMinds.Api.Modules.Quests;

/// <summary>A Quest's title, the interests (display words) it was made from, and its missions ordered by <c>Order</c>.</summary>
public sealed record QuestMissionContent(string Title, IReadOnlyList<string> Interests, IReadOnlyList<MissionContent> Missions);
