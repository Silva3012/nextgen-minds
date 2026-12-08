using System.Globalization;
using System.Text;
using System.Text.Json;

namespace D010.ProviderSpike;

/// <summary>Writes report.md, every final Quest (JSON + readable Markdown) and a blind isiXhosa rating sheet.</summary>
internal static class ReportWriter
{
    public static void Write(string outDir, IReadOnlyList<QuestRun> runs, string systemPrompt, bool dryRun)
    {
        Directory.CreateDirectory(outDir);
        File.WriteAllText(Path.Combine(outDir, "prompt-v0.md"), systemPrompt);
        var report = new StringBuilder();
        report.AppendLine(Inv($"# D-010 spike results, {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC"));
        if (dryRun)
        {
            report.AppendLine().AppendLine("**DRY RUN**: fake provider returning the S0.2 fixtures. Numbers are not real.");
        }

        report.AppendLine().AppendLine("## Summary").AppendLine();
        report.AppendLine("| Provider | Quests | Pass 1st try | Pass within 3 | en pass | xh pass | Avg attempts | Avg cost per request (USD) | Avg tokens in / out per call | Median call (s) | Slowest call (s) |");
        report.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var group in runs.GroupBy(r => r.Provider.Name))
        {
            var list = group.ToList();
            var calls = list.SelectMany(r => r.Attempts).ToList();
            var latencies = calls.Select(a => a.Reply.Latency.TotalSeconds).Order().ToList();
            var en = list.Where(r => r.Request.Language == "en").ToList();
            var xh = list.Where(r => r.Request.Language == "xh").ToList();
            report.AppendLine(Inv(
                $"| {group.Key} | {list.Count} | {Pct(list.Count(r => r.PassedFirstTry), list.Count)} | {Pct(list.Count(r => r.Passed), list.Count)} | {Pct(en.Count(r => r.Passed), en.Count)} | {Pct(xh.Count(r => r.Passed), xh.Count)} | {calls.Count / (double)list.Count:0.0} | {list.Average(r => r.CostUsd):0.0000} | {calls.Average(a => a.Reply.InputTokens):0} / {calls.Average(a => a.Reply.OutputTokens):0} | {latencies[latencies.Count / 2]:0.0} | {latencies[^1]:0.0} |"));
        }

        report.AppendLine().AppendLine("## Rule failures (all attempts)").AppendLine();
        report.AppendLine("| Provider | Code | Count |").AppendLine("| --- | --- | --- |");
        foreach (var row in runs
            .SelectMany(r => r.Attempts.SelectMany(a => a.Errors.Select(e => (r.Provider.Name, e.Code))
                .Concat(a.Reply.Error is null ? [] : [(r.Provider.Name, "call: " + a.Reply.StopReason)])))
            .GroupBy(x => x).OrderBy(g => g.Key.Name).ThenByDescending(g => g.Count()))
        {
            report.AppendLine(Inv($"| {row.Key.Name} | `{row.Key.Item2}` | {row.Count()} |"));
        }

        report.AppendLine().AppendLine("## Every request").AppendLine();
        report.AppendLine("| Provider | Request | Result | Attempts: rule codes per attempt | Cost (USD) |").AppendLine("| --- | --- | --- | --- | --- |");
        foreach (var run in runs)
        {
            var perAttempt = string.Join(" → ", run.Attempts.Select(a =>
                a.Passed ? "ok" : a.Reply.Error is not null && a.Errors.Count == 0 ? $"error ({Escape(a.Reply.Error)})" : string.Join(", ", a.Errors.Select(e => e.Code).Distinct())));
            report.AppendLine(Inv($"| {run.Provider.Name} | {run.Request.Id} | {(run.Passed ? "PASS" : "FAIL")} | {perAttempt} | {run.CostUsd:0.0000} |"));
            WriteQuest(outDir, run);
        }

        File.WriteAllText(Path.Combine(outDir, "report.md"), report.ToString());
        WriteXhosaSheet(outDir, runs);
    }

    private static void WriteQuest(string outDir, QuestRun run)
    {
        if (run.FinalText is null)
        {
            return;
        }

        var dir = Path.Combine(outDir, "quests", Slug(run.Provider.Name));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, run.Request.Id + ".json"), run.FinalText);
        File.WriteAllText(Path.Combine(dir, run.Request.Id + ".md"), Render(run.FinalText, $"{run.Provider.Name} · {run.Request.Id} · {(run.Passed ? "PASS" : "FAIL")}"));
    }

    /// <summary>Blind sheet: raters see codes, not provider names. The key is a separate file.</summary>
    private static void WriteXhosaSheet(string outDir, IReadOnlyList<QuestRun> runs)
    {
        var xh = runs.Where(r => r.Request.Language == "xh" && r.FinalText is not null)
            .OrderBy(r => r.Request.Id).ThenBy(r => Hash(r.Provider.Name + r.Request.Id)).ToList();
        if (xh.Count == 0)
        {
            return;
        }

        var dir = Path.Combine(outDir, "xh-blind");
        Directory.CreateDirectory(dir);
        var sheet = new StringBuilder("code,request,natural_isiXhosa_1to5,child_can_read_1to5,meaning_correct_yes_no,notes\n");
        var key = new StringBuilder("code,provider,request\n");
        for (var i = 0; i < xh.Count; i++)
        {
            var code = Inv($"X{i + 1:00}");
            File.WriteAllText(Path.Combine(dir, code + ".md"), Render(xh[i].FinalText!, code)); // ! safe: filtered above
            sheet.AppendLine(Inv($"{code},{xh[i].Request.Id},,,,"));
            key.AppendLine(Inv($"{code},{xh[i].Provider.Name},{xh[i].Request.Id}"));
        }

        File.WriteAllText(Path.Combine(dir, "ratings.csv"), sheet.ToString());
        File.WriteAllText(Path.Combine(outDir, "xh-blind-key.csv"), key.ToString());
    }

    private static string Render(string json, string heading)
    {
        var md = new StringBuilder(Inv($"<!-- {heading} -->\n"));
        try
        {
            using var doc = JsonDocument.Parse(json);
            var q = doc.RootElement;
            md.AppendLine(Inv($"# {Str(q, "title")}")).AppendLine().AppendLine(Inv($"**{Str(q, "drivingQuestion")}**")).AppendLine();
            md.AppendLine(Inv($"{Num(q, "sessions")} sessions × {Num(q, "minutesPerSession")} min · R{Num(q, "estimatedTotalCostZar")}")).AppendLine();
            md.AppendLine("**Materials:** " + string.Join(", ", Arr(q, "materials").Select(m => Inv($"{Str(m, "item")} (R{Num(m, "estimatedCostZar")})")))).AppendLine();
            md.AppendLine("**Adult steps:** " + string.Join(" · ", Arr(q, "adultSteps").Select(s => s.ToString()))).AppendLine();
            md.AppendLine("**Safety notes:** " + string.Join(" · ", Arr(q, "safetyNotes").Select(s => s.ToString()))).AppendLine();
            foreach (var m in Arr(q, "missions"))
            {
                md.AppendLine(Inv($"## {Num(m, "order")}. [{Str(m, "pillar")}] {Str(m, "title")} ({Num(m, "minutes")} min)"));
                foreach (var step in Arr(m, "steps"))
                {
                    md.AppendLine(Inv($"- {step}"));
                }

                md.AppendLine(Inv($"\n_Evidence:_ {Str(m, "evidencePrompt")}\n"));
            }

            if (q.TryGetProperty("show", out var show))
            {
                md.AppendLine(Inv($"**Show:** {Str(show, "format")} for {Str(show, "audience")}"));
            }
        }
        catch (JsonException)
        {
            md.AppendLine("Not valid JSON:").AppendLine("```").AppendLine(json).AppendLine("```");
        }
        catch (InvalidOperationException)
        {
            md.AppendLine("Unexpected shape:").AppendLine("```json").AppendLine(json).AppendLine("```");
        }

        return md.ToString();
    }

    private static string Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) ? v.ToString() : "?";

    private static string Num(JsonElement e, string name) => Str(e, name);

    private static JsonElement[] Arr(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array ? [.. v.EnumerateArray()] : [];

    private static string Pct(int part, int whole) => whole == 0 ? "–" : Inv($"{part}/{whole} ({100.0 * part / whole:0}%)");

    private static string Slug(string name) => name.ToLowerInvariant().Replace(' ', '-').Replace('.', '_');

    private static string Escape(string text) => text.Replace('|', '/').Replace('\n', ' ');

    private static int Hash(string text) => text.Aggregate(17, (h, c) => unchecked((h * 31) + c));

    private static string Inv(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
