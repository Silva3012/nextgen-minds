namespace NextGenMinds.Api.Modules.Quests.Generation;

/// <summary>
/// What a Quest is generated from. It has no child name, id or other identifier: nothing here can leak into a prompt or a log.
/// </summary>
/// <param name="Interests">Topics the child picked.</param>
/// <param name="Sessions">How many sessions the Quest should fit in.</param>
/// <param name="MinutesPerSession">Length of one session.</param>
/// <param name="AgeBand">Age band of the Quest, <c>9-12</c> for now.</param>
public sealed record QuestRequest(
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession,
    string AgeBand = "9-12");
