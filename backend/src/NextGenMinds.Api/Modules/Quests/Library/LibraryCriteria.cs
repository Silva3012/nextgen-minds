namespace NextGenMinds.Api.Modules.Quests.Library;

/// <summary>What a library Quest has to match: the child's picks and the child asking.</summary>
/// <param name="ChildId">The child asking. Their own Quests and ones they already copied are never offered back.</param>
/// <param name="Interests">The keys the child picked.</param>
/// <param name="Sessions">The number of sessions asked for.</param>
/// <param name="MinutesPerSession">The minutes per session asked for.</param>
/// <param name="LibraryQuestId">Set to check one specific Quest again (the use endpoint); null to find the best.</param>
internal sealed record LibraryCriteria(
    Guid ChildId,
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession,
    Guid? LibraryQuestId = null);
