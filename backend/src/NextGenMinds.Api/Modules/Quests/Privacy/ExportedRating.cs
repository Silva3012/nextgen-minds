namespace NextGenMinds.Api.Modules.Quests.Privacy;

public sealed record ExportedRating(Guid QuestId, int Stars, string? Comment, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
