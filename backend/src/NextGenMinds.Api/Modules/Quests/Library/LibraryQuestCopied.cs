namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>Body of the 201 answer to <c>POST /quest-library/{libraryQuestId}/use</c>.</summary>
/// <param name="QuestId">The child's own new Draft. Open <c>/projects/{questId}</c>.</param>
public sealed record LibraryQuestCopied(Guid QuestId);
