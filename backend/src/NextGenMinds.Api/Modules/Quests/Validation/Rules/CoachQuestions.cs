using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>The coach questions of a Quest with their paths. A v1 Quest has none, so its rules find nothing to check.</summary>
internal static class CoachQuestions
{
    public static IEnumerable<(string Path, string Text)> Of(Quest quest) =>
        quest.Missions
            .Select((mission, index) => (Path: $"missions[{index}].coachQuestion", Text: mission.CoachQuestion))
            .Where(item => !string.IsNullOrWhiteSpace(item.Text))
            .Select(item => (item.Path, item.Text!));
}
