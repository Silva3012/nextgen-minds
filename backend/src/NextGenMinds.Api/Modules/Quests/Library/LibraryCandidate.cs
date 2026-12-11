namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>
/// A library Quest as the library reads it. It deliberately has no family, child or request id: nothing that
/// identifies the family that made it ever leaves <see cref="QuestLibrary"/>.
/// </summary>
internal sealed record LibraryCandidate(
    Guid Id,
    string AgeBand,
    string[] QuestInterests,
    string[] PickedInterests,
    int SchemaVersion,
    string Content,
    int Sessions,
    int MinutesPerSession);
