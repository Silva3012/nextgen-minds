using System.Globalization;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Evals;

/// <summary>Reads the command line: <c>--only a,b --limit 3 --max-cost-usd 0.25 --ratings file.csv</c>.</summary>
internal static class EvalArguments
{
    public const string Usage =
        "Usage: dotnet run --project backend/evals/NextGenMinds.Evals -- [--limit N] [--only id1,id2] [--max-cost-usd 0.50] | --ratings <ratings.csv>"
        + " (optional: --requests <file>, --out <reports folder>) | export-ratings --connection <connection string> [--out <file.csv>]";

    private static readonly string[] _known = ["only", "limit", "max-cost-usd", "ratings", "requests", "out"];

    public static Result<EvalOptions, string> Parse(IReadOnlyList<string> args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Count; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || !_known.Contains(args[i][2..]))
            {
                return Fail($"Could not read '{args[i]}'.");
            }

            if (i + 1 >= args.Count)
            {
                return Fail($"{args[i]} needs a value.");
            }

            values[args[i][2..]] = args[i + 1];
        }

        int? limit = null;
        if (values.TryGetValue("limit", out var limitText))
        {
            if (!int.TryParse(limitText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed < 1)
            {
                return Fail("--limit must be a whole number above 0.");
            }

            limit = parsed;
        }

        var maxCost = EvalOptions.DefaultMaxCostUsd;
        if (values.TryGetValue("max-cost-usd", out var costText)
            && (!decimal.TryParse(costText, NumberStyles.Number, CultureInfo.InvariantCulture, out maxCost) || maxCost <= 0))
        {
            return Fail("--max-cost-usd must be a number above 0, for example 0.50.");
        }

        var only = values.TryGetValue("only", out var onlyText)
            ? onlyText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];

        return Result<EvalOptions, string>.Success(new EvalOptions(
            values.GetValueOrDefault("ratings"),
            only,
            limit,
            maxCost,
            values.GetValueOrDefault("requests"),
            values.GetValueOrDefault("out")));
    }

    private static Result<EvalOptions, string> Fail(string message) => Result<EvalOptions, string>.Failure(message);
}
