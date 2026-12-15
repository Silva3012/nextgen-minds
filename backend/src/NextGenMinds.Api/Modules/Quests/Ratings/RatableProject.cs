namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>One finished project of the family on <c>GET /parent/ratings</c>.</summary>
/// <param name="QuestId">The Quest id, used to save the rating.</param>
/// <param name="ChildName">The child's first name.</param>
/// <param name="QuestTitle">The project's name.</param>
/// <param name="FinishedAt">When the last mission was finished.</param>
/// <param name="Stars">The parent's rating, 1 to 5, or null when not rated yet.</param>
/// <param name="Comment">The parent's comment, or null.</param>
public sealed record RatableProject(Guid QuestId, string ChildName, string QuestTitle, DateTimeOffset FinishedAt, int? Stars, string? Comment);
