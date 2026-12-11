namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Body of <c>POST /quest-requests</c>.</summary>
/// <param name="Interests">Keys from the fixed list (football, music, animals, food, fashion, gaming, space, nature). At most 3.</param>
/// <param name="Noticed">"Something you noticed", optional, short. Needed when no interest is picked.</param>
/// <param name="Sessions">How many sessions the project should fit in. Defaults to 6.</param>
/// <param name="MinutesPerSession">Length of one session in minutes. Defaults to 45.</param>
public sealed record CreateQuestRequest(
    IReadOnlyList<string>? Interests = null,
    string? Noticed = null,
    int Sessions = QuestRequestBounds.DefaultSessions,
    int MinutesPerSession = QuestRequestBounds.DefaultMinutesPerSession);
