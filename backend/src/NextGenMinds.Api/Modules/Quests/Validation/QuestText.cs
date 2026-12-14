using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>A piece of text from the Quest and where it lives.</summary>
internal readonly record struct TextField(string Path, string Text);

/// <summary>Walks a Quest and lists its text, so each rule does not have to know the shape.</summary>
internal static class QuestText
{
    /// <summary>All free text in the Quest, for scanning (blocked terms, food).</summary>
    public static IReadOnlyList<TextField> All(Quest quest) => Collect(quest, includeSafetyNotes: true);

    /// <summary>
    /// Text that tells someone what to do (everything except safetyNotes, which describe what to avoid).
    /// Includes adultSteps: an adult doing a blocked activity is still blocked.
    /// </summary>
    public static IReadOnlyList<TextField> InstructionText(Quest quest) => Collect(quest, includeSafetyNotes: false);

    private static List<TextField> Collect(Quest quest, bool includeSafetyNotes)
    {
        var fields = new List<TextField>(ChildFacing(quest))
        {
            new("ageBand", quest.AgeBand),
        };
        Add(fields, "interests", quest.Interests);
        Add(fields, "adultSteps", quest.AdultSteps);
        if (includeSafetyNotes)
        {
            Add(fields, "safetyNotes", quest.SafetyNotes);
        }

        for (var i = 0; i < quest.Materials.Count; i++)
        {
            fields.Add(new TextField($"materials[{i}].item", quest.Materials[i].Item));
        }

        for (var i = 0; i < quest.Missions.Count; i++)
        {
            Add(fields, $"missions[{i}].skills", quest.Missions[i].Skills);
        }

        return fields;
    }

    /// <summary>Text the child reads: title, question, mission text (coach question included) and the Show plan.</summary>
    public static IReadOnlyList<TextField> ChildFacing(Quest quest)
    {
        var fields = new List<TextField>
        {
            new("title", quest.Title),
            new("drivingQuestion", quest.DrivingQuestion),
            new("show.audience", quest.Show.Audience),
            new("show.format", quest.Show.Format),
        };
        for (var i = 0; i < quest.Missions.Count; i++)
        {
            var mission = quest.Missions[i];
            fields.Add(new TextField($"missions[{i}].title", mission.Title));
            Add(fields, $"missions[{i}].steps", mission.Steps);
            fields.Add(new TextField($"missions[{i}].evidencePrompt", mission.EvidencePrompt));
            if (mission.CoachQuestion is not null)
            {
                fields.Add(new TextField($"missions[{i}].coachQuestion", mission.CoachQuestion));
            }
        }

        return fields;
    }

    private static void Add(List<TextField> fields, string path, IReadOnlyList<string> values)
    {
        for (var i = 0; i < values.Count; i++)
        {
            fields.Add(new TextField($"{path}[{i}]", values[i]));
        }
    }
}
