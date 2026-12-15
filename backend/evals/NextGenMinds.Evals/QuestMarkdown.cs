using System.Globalization;
using System.Text;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Evals;

/// <summary>
/// Writes one request's result as a Markdown page a parent or teacher can read without any tools:
/// the request on top, then the Quest (or why there is none), then a pointer to the rating sheet.
/// </summary>
internal static class QuestMarkdown
{
    public static string Render(EvalRequest request, Quest quest)
    {
        var text = new StringBuilder();
        AppendRequest(text, request);

        AppendQuest(text, quest, "#");
        AppendRatingPointer(text, request);
        return text.ToString();
    }

    private static void AppendQuest(StringBuilder text, Quest quest, string h1)
    {
        var h2 = h1 + "#";
        var h3 = h2 + "#";
        text.AppendLine(CultureInfo.InvariantCulture, $"{h1} {quest.Title}").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"**Driving question:** {quest.DrivingQuestion}").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"**Interests:** {string.Join(", ", quest.Interests)}").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"**Plan:** {quest.Sessions} sessions of {quest.MinutesPerSession} minutes, for ages {quest.AgeBand}.").AppendLine();

        text.AppendLine(h2 + " Materials").AppendLine();
        foreach (var material in quest.Materials)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- {material.Item} (about R{Money(material.EstimatedCostZar)})");
        }

        text.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"Estimated total: R{Money(quest.EstimatedTotalCostZar)}").AppendLine();

        AppendList(text, h2, "Steps for the adult", quest.AdultSteps);
        AppendList(text, h2, "Safety notes", quest.SafetyNotes);

        text.AppendLine(h2 + " Missions").AppendLine();
        foreach (var mission in quest.Missions.OrderBy(mission => mission.Order))
        {
            AppendMission(text, mission, h3);
        }

        text.AppendLine(h2 + " The Show").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Audience:** {quest.Show.Audience}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Format:** {quest.Show.Format}").AppendLine();
    }

    public static string RenderFailure(EvalRequest request, QuestGenerationFailure failure, BlockedDraft? blocked = null)
    {
        var text = new StringBuilder();
        AppendRequest(text, request);

        text.AppendLine("# No Quest was made").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"**Code:** `{failure.Code}`").AppendLine();
        text.AppendLine(failure.Message).AppendLine();
        if (failure.Reasons.Count > 0)
        {
            text.AppendLine("## Reasons").AppendLine();
            foreach (var reason in failure.Reasons)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- {reason}");
            }

            text.AppendLine();
        }

        text.AppendLine("Nothing here to rate: this request counts as not passed.");
        if (blocked is not null)
        {
            AppendBlocked(text, blocked);
        }

        return text.ToString();
    }

    private static void AppendBlocked(StringBuilder text, BlockedDraft blocked)
    {
        text.AppendLine().AppendLine("---").AppendLine();
        text.AppendLine("## The Quest the safety review blocked").AppendLine();
        text.AppendLine("Read it against the reasons above to check whether the objection is fair.").AppendLine();
        if (blocked.Quest is not null)
        {
            AppendQuest(text, blocked.Quest, "###");
            return;
        }

        text.AppendLine("It could not be read back as a Quest, so here is the raw JSON.").AppendLine();
        text.AppendLine("```json").AppendLine(blocked.Json).AppendLine("```");
    }

    private static void AppendRequest(StringBuilder text, EvalRequest request)
    {
        text.AppendLine(CultureInfo.InvariantCulture, $"> **Request `{request.Id}`**: {string.Join(", ", request.Interests)}; {request.Sessions} sessions of {request.MinutesPerSession} minutes.");
        text.AppendLine(CultureInfo.InvariantCulture, $"> Why it is in the set: {request.Why}").AppendLine();
    }

    private static void AppendMission(StringBuilder text, Mission mission, string heading)
    {
        text.AppendLine(CultureInfo.InvariantCulture, $"{heading} {mission.Order}. {mission.Title} ({mission.Pillar}, {mission.Minutes} min)").AppendLine();
        for (var i = 0; i < mission.Steps.Count; i++)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"{i + 1}. {mission.Steps[i]}");
        }

        text.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"**Evidence to keep:** {mission.EvidencePrompt}").AppendLine();
        if (mission.CoachQuestion is not null)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"**Coach question:** {mission.CoachQuestion}").AppendLine();
        }

        text.AppendLine(CultureInfo.InvariantCulture, $"**Skills:** {string.Join(", ", mission.Skills)}").AppendLine();
    }

    private static void AppendList(StringBuilder text, string level, string heading, IReadOnlyList<string> items)
    {
        text.AppendLine(CultureInfo.InvariantCulture, $"{level} {heading}").AppendLine();
        foreach (var item in items)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- {item}");
        }

        text.AppendLine();
    }

    private static void AppendRatingPointer(StringBuilder text, EvalRequest request) =>
        text.AppendLine("---").AppendLine().AppendLine(CultureInfo.InvariantCulture, $"Rate this Quest in `ratings.csv` with `quest_id` = `{request.Id}`.");

    private static string Money(decimal amount) => amount.ToString("0.##", CultureInfo.InvariantCulture);
}
