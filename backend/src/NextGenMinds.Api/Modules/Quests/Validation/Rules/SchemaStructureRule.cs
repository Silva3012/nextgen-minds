using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation.Rules;

/// <summary>
/// Rule 1 (second half): structure that a JSON Schema cannot express. Unique mission keys, order 1..n,
/// positive numbers, non-empty lists, no blank text. Shape and version are handled by <see cref="QuestParser"/>.
/// </summary>
public sealed class SchemaStructureRule : IQuestRule
{
    private const string SupportedAgeBand = "9-12";

    public IReadOnlyList<QuestValidationError> Evaluate(Quest quest)
    {
        var errors = new List<QuestValidationError>();

        if (quest.AgeBand != SupportedAgeBand)
        {
            errors.Add(new(QuestErrorCodes.SchemaUnsupportedAgeBand, $"ageBand must be \"{SupportedAgeBand}\".", "ageBand"));
        }

        Positive(errors, quest.Sessions, "sessions");
        Positive(errors, quest.MinutesPerSession, "minutesPerSession");
        NotBlank(errors, quest.Title, "title");
        NotBlank(errors, quest.DrivingQuestion, "drivingQuestion");
        NotBlank(errors, quest.Show.Audience, "show.audience");
        NotBlank(errors, quest.Show.Format, "show.format");
        NotEmpty(errors, quest.Interests, "interests");
        NotEmpty(errors, quest.Missions, "missions");

        if (quest.EstimatedTotalCostZar < 0)
        {
            errors.Add(new(QuestErrorCodes.SchemaNegativeCost, "estimatedTotalCostZar cannot be negative.", "estimatedTotalCostZar"));
        }

        for (var i = 0; i < quest.Materials.Count; i++)
        {
            NotBlank(errors, quest.Materials[i].Item, $"materials[{i}].item");
            if (quest.Materials[i].EstimatedCostZar < 0)
            {
                errors.Add(new(QuestErrorCodes.SchemaNegativeCost, "A material cannot cost less than zero.", $"materials[{i}].estimatedCostZar"));
            }
        }

        CheckMissions(errors, quest.Missions);
        return errors;
    }

    private static void CheckMissions(List<QuestValidationError> errors, IReadOnlyList<Mission> missions)
    {
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < missions.Count; i++)
        {
            var mission = missions[i];
            var path = $"missions[{i}]";
            NotBlank(errors, mission.Key, $"{path}.key");
            NotBlank(errors, mission.Title, $"{path}.title");
            NotBlank(errors, mission.EvidencePrompt, $"{path}.evidencePrompt");
            NotEmpty(errors, mission.Steps, $"{path}.steps");
            NotEmpty(errors, mission.Skills, $"{path}.skills");
            Positive(errors, mission.Minutes, $"{path}.minutes");
            for (var s = 0; s < mission.Steps.Count; s++)
            {
                NotBlank(errors, mission.Steps[s], $"{path}.steps[{s}]");
            }

            if (!seenKeys.Add(mission.Key))
            {
                errors.Add(new(QuestErrorCodes.SchemaDuplicateMissionKey, $"Mission key \"{mission.Key}\" is used more than once.", $"{path}.key"));
            }
        }

        var orders = missions.Select(m => m.Order).Order().ToList();
        if (!orders.SequenceEqual(Enumerable.Range(1, missions.Count)))
        {
            errors.Add(new(QuestErrorCodes.SchemaOrderInvalid, $"Mission order values must be exactly 1 to {missions.Count}, each used once.", "missions"));
        }
    }

    private static void Positive(List<QuestValidationError> errors, int value, string path)
    {
        if (value <= 0)
        {
            errors.Add(new(QuestErrorCodes.SchemaNotPositive, "The value must be greater than zero.", path));
        }
    }

    private static void NotBlank(List<QuestValidationError> errors, string value, string path)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new(QuestErrorCodes.SchemaBlankText, "The text must not be blank.", path));
        }
    }

    private static void NotEmpty<T>(List<QuestValidationError> errors, IReadOnlyList<T> list, string path)
    {
        if (list.Count == 0)
        {
            errors.Add(new(QuestErrorCodes.SchemaEmptyList, "The list must have at least one entry.", path));
        }
    }
}
