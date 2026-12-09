using System.Globalization;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.GenerateQuest;

/// <summary>Plain-text table of the AI calls: purpose, prompt version, model, tokens, cost, latency, outcome.</summary>
internal static class CallTable
{
    private static readonly string[] _headers =
        ["Purpose", "Prompt", "Model", "Tokens in", "Tokens out", "Cost (USD)", "Latency", "Outcome"];

    public static string Render(IReadOnlyList<AiCallRecord> calls)
    {
        var rows = calls.Select(call => new[]
        {
            call.Purpose,
            call.PromptVersion,
            call.Model,
            call.InputTokens.ToString(CultureInfo.InvariantCulture),
            call.OutputTokens.ToString(CultureInfo.InvariantCulture),
            call.CostUsd.ToString("0.000000", CultureInfo.InvariantCulture),
            $"{call.Latency.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s",
            call.Outcome,
        }).ToList();

        var widths = _headers.Select((header, column) =>
            rows.Select(row => row[column].Length).Append(header.Length).Max()).ToArray();

        var lines = new List<string> { Line(_headers, widths), string.Join("  ", widths.Select(width => new string('-', width))) };
        lines.AddRange(rows.Select(row => Line(row, widths)));

        var total = calls.Sum(call => call.CostUsd).ToString("0.000000", CultureInfo.InvariantCulture);
        lines.Add($"{calls.Count} call(s), total cost USD {total}");
        return string.Join(Environment.NewLine, lines);
    }

    private static string Line(IReadOnlyList<string> cells, int[] widths) =>
        string.Join("  ", cells.Select((cell, column) => cell.PadRight(widths[column]))).TrimEnd();
}
