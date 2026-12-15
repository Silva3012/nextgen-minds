namespace NextGenMinds.Api.Modules.Portfolio.Progress.Badges;

/// <summary>"First mission": the first mission finished, in any pillar. Earned when it was finished.</summary>
public sealed class FirstMissionRule : IBadgeRule
{
    public const string Key = "first-mission";

    public IReadOnlyList<BadgeView> Evaluate(BadgeSnapshot snapshot) =>
        snapshot.FinishedMissions.Count == 0
            ? []
            : [new BadgeView(Key, "First mission", null, null, snapshot.FinishedMissions.Min(m => m.CompletedAt))];
}
