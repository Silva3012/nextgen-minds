using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Rule 2 (domain rule 2): at least one mission for each of Create, Discover, Engineer and Build,
/// and exactly one Show mission, which is the last by order.
/// </summary>
public sealed class PillarCoverageRule : IQuestRule
{
    private static readonly Pillar[] _corePillars = [Pillar.Create, Pillar.Discover, Pillar.Engineer, Pillar.Build];

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();

        foreach (var pillar in _corePillars.Where(p => quest.Missions.All(m => m.Pillar != p)))
        {
            errors.Add(new(QuestErrorCodes.PillarsMissing, $"The Quest has no {pillar} mission. It needs at least one.", "missions"));
        }

        var shows = quest.Missions.Where(m => m.Pillar == Pillar.Show).ToList();
        if (shows.Count != 1)
        {
            errors.Add(new(QuestErrorCodes.ShowNotExactlyOne, $"The Quest needs exactly one Show mission, but has {shows.Count}.", "missions"));
        }
        else if (shows[0].Order != quest.Missions.Max(m => m.Order))
        {
            var index = quest.Missions.ToList().IndexOf(shows[0]);
            errors.Add(new(QuestErrorCodes.ShowNotLast, "The Show mission must be the last mission by order.", $"missions[{index}].order"));
        }

        return errors;
    }
}
