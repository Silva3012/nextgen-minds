namespace NextGenMinds.Api.Modules.Quests.Review;

/// <summary>The final Show mission: what the child shows, to whom, and how.</summary>
public sealed record QuestShowView(string Title, string Audience, string Format);
