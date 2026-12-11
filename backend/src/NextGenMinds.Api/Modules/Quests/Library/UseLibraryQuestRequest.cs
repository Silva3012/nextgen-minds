namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>Body of <c>POST /quest-library/{libraryQuestId}/use</c>: the child's picks, stored on the child's own request.</summary>
/// <param name="Interests">The keys the child picked.</param>
/// <param name="Sessions">The number of sessions asked for.</param>
/// <param name="MinutesPerSession">The minutes per session asked for.</param>
public sealed record UseLibraryQuestRequest(
    IReadOnlyList<string>? Interests = null,
    int Sessions = Requests.QuestRequestBounds.DefaultSessions,
    int MinutesPerSession = Requests.QuestRequestBounds.DefaultMinutesPerSession);
