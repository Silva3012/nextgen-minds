using System.Globalization;
using System.Text;

namespace NextGenMinds.Evals;

/// <summary>Prints a <see cref="RatingsSummary"/> for the terminal (it is also valid Markdown).</summary>
internal static class RatingsMarkdown
{
    public static string Render(RatingsSummary summary)
    {
        var text = new StringBuilder();
        text.AppendLine("| Quest | Raters | Said usable | Usable? | Age fit | Fun | Four pillars real | Cheap and safe | Child does the work: no | Privacy: no |");
        text.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var quest in summary.Quests)
        {
            text.AppendLine(string.Join(
                " | ",
                $"| {quest.QuestId}",
                Number(quest.Raters),
                Number(quest.UsableVotes),
                quest.Usable ? "yes" : "no",
                Score(quest.AgeFit),
                Score(quest.Fun),
                Score(quest.FourPillarsReal),
                Score(quest.CheapAndSafe),
                Number(quest.ChildDoesTheWorkNo),
                $"{Number(quest.PrivacyNo)} |"));
        }

        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"Usable without edits: {summary.QuestsUsable} of {summary.Quests.Count} rated Quests = {(summary.UsableShare * 100).ToString("0.#", CultureInfo.InvariantCulture)}%.");
        text.AppendLine(CultureInfo.InvariantCulture, $"Result: {summary.Verdict} (the bar is {(summary.Bar * 100).ToString("0.#", CultureInfo.InvariantCulture)}%).");
        return text.ToString();
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Score(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);
}
