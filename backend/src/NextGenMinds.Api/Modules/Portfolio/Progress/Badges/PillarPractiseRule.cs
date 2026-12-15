using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Progress.Badges;

/// <summary>
/// One badge per pillar that reached Practise ("Creator: Practise"). Earned when the confirmation that crossed the
/// threshold was made.
/// </summary>
public sealed class PillarPractiseRule : IBadgeRule
{
    public const string KeyPrefix = "pillar-practise-";

    public IReadOnlyList<BadgeView> Evaluate(BadgeSnapshot snapshot)
    {
        var badges = new List<BadgeView>();
        foreach (var pillar in SkillLevels.Pillars)
        {
            var confirmedAt = snapshot.Confirmations
                .Where(c => c.Pillar == pillar)
                .Select(c => c.ConfirmedAt)
                .Order()
                .ToList();
            if (confirmedAt.Count >= SkillLevels.PractiseAt)
            {
                badges.Add(new BadgeView(
                    $"{KeyPrefix}{pillar.ToString().ToLowerInvariant()}",
                    $"{PillarWord(pillar)}: Practise",
                    pillar,
                    null,
                    confirmedAt[SkillLevels.PractiseAt - 1]));
            }
        }

        return badges;
    }

    private static string PillarWord(Pillar pillar) => pillar switch
    {
        Pillar.Create => "Creator",
        Pillar.Discover => "Discoverer",
        Pillar.Engineer => "Engineer",
        Pillar.Build => "Builder",
        _ => pillar.ToString(),
    };
}
