using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Review;

/// <summary>One mission on the project page. Steps and evidence prompts wait for the mission player (M3).</summary>
public sealed record QuestMissionView(string Key, int Order, Pillar Pillar, string Title, int Minutes);
