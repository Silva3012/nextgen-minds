namespace NextGenMinds.Api.Modules.Portfolio.Progress;

/// <summary>Turns a snapshot into levels and badges. Pure, so it needs no database to test.</summary>
public sealed class ProgressBuilder(IEnumerable<IBadgeRule> rules)
{
    private readonly IReadOnlyList<IBadgeRule> _rules = [.. rules];

    public ProgressView Build(BadgeSnapshot snapshot)
    {
        var pillars = SkillLevels.Pillars
            .Select(pillar =>
            {
                var count = snapshot.Confirmations.Count(c => c.Pillar == pillar);
                return new PillarProgress(pillar, SkillLevels.LevelFor(count), count, SkillLevels.NextLevelAt(count));
            })
            .ToList();

        var badges = _rules
            .SelectMany(rule => rule.Evaluate(snapshot))
            .OrderByDescending(b => b.EarnedAt)
            .ThenBy(b => b.Key, StringComparer.Ordinal)
            .ToList();
        return new ProgressView(pillars, badges);
    }
}
