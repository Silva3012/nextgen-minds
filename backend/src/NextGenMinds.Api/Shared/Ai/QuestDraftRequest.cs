namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// Everything one generator call needs. It carries no child name or other identifier.
/// </summary>
/// <param name="Interests">Topics the child picked.</param>
/// <param name="Sessions">How many sessions the Quest should fit in.</param>
/// <param name="MinutesPerSession">Length of one session.</param>
/// <param name="AgeBand">For example <c>9-12</c>.</param>
/// <param name="Language">Quest language code. Always <c>en</c> for now.</param>
/// <param name="RuleValues">
/// Values for the prompt's rule placeholders (allowlist, blocked terms, limits), taken from the Quest validator's own data.
/// </param>
/// <param name="Rejected">The previous draft and why it was rejected, on a retry.</param>
public sealed record QuestDraftRequest(
    IReadOnlyList<string> Interests,
    int Sessions,
    int MinutesPerSession,
    string AgeBand,
    string Language,
    IReadOnlyDictionary<string, string> RuleValues,
    RejectedDraft? Rejected);
