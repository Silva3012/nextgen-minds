namespace NextGenMinds.Api.Modules.Portfolio.Progress.Badges;

/// <summary>
/// "Quest stamp": one per finished project whose every mission (all four pillars and Show) has a Ready photo or voice
/// note. Earned when the project was finished.
/// </summary>
public sealed class QuestStampRule : IBadgeRule
{
    public const string KeyPrefix = "quest-stamp-";

    public IReadOnlyList<BadgeView> Evaluate(BadgeSnapshot snapshot) =>
        [.. snapshot.FinishedAssignments
            .Where(a => a.MissionKeys.Count > 0 && a.MissionKeys.All(key => snapshot.EvidenceReady.Contains((a.AssignmentId, key))))
            .Select(a => new BadgeView($"{KeyPrefix}{a.AssignmentId:D}", "Quest stamp", null, a.QuestTitle, a.CompletedAt))];
}
