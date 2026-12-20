using System.Globalization;
using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Library.Seed;

namespace NextGenMinds.Evals;

/// <summary>Writes a run to <c>&lt;reports&gt;/&lt;yyyyMMdd-HHmmss&gt;-&lt;model&gt;/</c>: summary.md, summary.json, quests/&lt;id&gt;.md and, for each Quest that passed, quests/&lt;id&gt;.json.</summary>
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
            if (outcome.Quest is not null)
            {
                await File.WriteAllTextAsync(Path.Combine(questFolder, outcome.Request.Id + ".json"), SeedFileJson(summary, outcome), cancellationToken);
            }
        }

        await File.WriteAllTextAsync(Path.Combine(folder, "summary.md"), SummaryMarkdown.Render(summary), cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(folder, "summary.json"), JsonSerializer.Serialize(summary, _json), cancellationToken);
        return folder;
    }

    /// <summary>
    /// The Quest in the library seed file format (backend/library-seed), so a chosen file is copied across as it is. Only Quests
    /// that passed schema, rules, request fidelity and the safety review get one.
    /// </summary>
    public static string SeedFileJson(EvalSummary summary, RequestOutcome outcome) =>
        LibrarySeedFile.Create(
            outcome.Request.Interests,
            outcome.Request.Sessions,
            outcome.Request.MinutesPerSession,
            outcome.Quest!,
            new LibrarySeedSource(outcome.Request.Id, summary.Model, summary.GeneratedAtUtc)).ToJson();

    public static string FolderName(EvalSummary summary)
    {
        var model = new string([.. summary.Model.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' ? c : '_')]);
        return $"{summary.GeneratedAtUtc.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{model}";
    }
}
