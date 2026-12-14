using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Review;

/// <summary>One mission on the project page. Steps and evidence prompts are in the mission player; the coach question is shown here too (fixed pillar question for a v1 Quest).</summary>
public sealed record QuestMissionView(string Key, int Order, Pillar Pillar, string Title, int Minutes, string CoachQuestion);
