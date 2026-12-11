namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>Body of the 200 answer to <c>POST /quest-library/match</c>: a library project the child can try.</summary>
/// <param name="LibraryQuestId">The library Quest. Send it to <c>POST /quest-library/{libraryQuestId}/use</c>.</param>
/// <param name="Title">The project's name.</param>
/// <param name="Interests">The words for the interests it was made for, for example "Football". Always a subset of what the child picked.</param>
/// <param name="Sessions">How many sessions it fits in.</param>
/// <param name="MinutesPerSession">Length of one session in minutes.</param>
/// <param name="MissionCount">How many missions it has.</param>
public sealed record LibraryOffer(
    Guid LibraryQuestId,
    string Title,
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession,
    int MissionCount);
