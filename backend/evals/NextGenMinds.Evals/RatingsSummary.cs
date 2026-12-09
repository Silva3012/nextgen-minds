namespace NextGenMinds.Evals;

/// <summary>The ratings of one Quest.</summary>
/// <param name="Usable">A strict majority of its raters said it was usable without edits.</param>
internal sealed record QuestRatingSummary(
    string QuestId,
    int Raters,
    int UsableVotes,
    bool Usable,
    double AgeFit,
    double Fun,
    double FourPillarsReal,
    double CheapAndSafe,
    int ChildDoesTheWorkNo,
    int PrivacyNo);

internal sealed record RatingsSummary(
    IReadOnlyList<QuestRatingSummary> Quests,
    int QuestsUsable,
    double UsableShare,
    double Bar,
    string Verdict);
