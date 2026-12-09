using System.Globalization;
using System.Text.Json;

namespace NextGenMinds.Evals;

/// <summary>Writes a run to <c>&lt;reports&gt;/&lt;yyyyMMdd-HHmmss&gt;-&lt;model&gt;/</c>: summary.md, summary.json and quests/&lt;id&gt;.md.</summary>
internal static class ReportWriter
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <returns>The folder the report went to.</returns>
    public static async Task<string> WriteAsync(
        string reportsRoot,
        EvalSummary summary,
        IReadOnlyList<RequestOutcome> outcomes,
        CancellationToken cancellationToken)
    {
        var folder = Path.Combine(reportsRoot, FolderName(summary));
        var questFolder = Path.Combine(folder, "quests");
        Directory.CreateDirectory(questFolder);

        foreach (var outcome in outcomes)
        {
            var markdown = outcome.Quest is not null
                ? QuestMarkdown.Render(outcome.Request, outcome.Quest)
                : QuestMarkdown.RenderFailure(outcome.Request, outcome.Failure!, outcome.BlockedDraft);
            await File.WriteAllTextAsync(Path.Combine(questFolder, outcome.Request.Id + ".md"), markdown, cancellationToken);
        }

        await File.WriteAllTextAsync(Path.Combine(folder, "summary.md"), SummaryMarkdown.Render(summary), cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(folder, "summary.json"), JsonSerializer.Serialize(summary, _json), cancellationToken);
        return folder;
    }

    public static string FolderName(EvalSummary summary)
    {
        var model = new string([.. summary.Model.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' ? c : '_')]);
        return $"{summary.GeneratedAtUtc.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{model}";
    }
}
