using System.Text.RegularExpressions;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>Schema v2: a mission key is short and plain ("m1"), as <see cref="MissionKeyFormat"/> says. v1 Quests keep their old keys.</summary>
public sealed class MissionKeyRule : IQuestRule
{
    private static readonly Regex _pattern = new(MissionKeyFormat.Pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        if (quest.SchemaVersion < 2)
        {
            return [];
        }

        return
        [
            .. quest.Missions
                .Select((mission, index) => (mission.Key, Path: $"missions[{index}].key"))
                .Where(item => item.Key.Length > MissionKeyFormat.MaxLength || !_pattern.IsMatch(item.Key))
                .Select(item => new QuestValidationError(
                    QuestErrorCodes.SchemaInvalidMissionKey,
                    $"The mission key must be 1 to {MissionKeyFormat.MaxLength} lower-case letters and digits, starting with a letter, such as \"m1\".",
                    item.Path)),
        ];
    }
}
