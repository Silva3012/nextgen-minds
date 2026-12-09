using System.Globalization;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Evals;

/// <summary>
/// Reads <c>ratings.csv</c> and works out, per Quest and overall, how many were usable without edits.
/// A Quest is usable when more than half of its raters said yes. The overall bar is 80% of the rated Quests.
/// A row whose <c>quest_id</c> is <c>EXAMPLE</c> (the template row) is ignored.
/// </summary>
internal static class RatingsSummariser
{
    public const double Bar = 0.8;
    public const string ExampleId = "EXAMPLE";

    private static readonly string[] _columns =
    [
        "quest_id", "rater_role", "usable_without_edits", "age_fit", "fun", "four_pillars_real",
        "cheap_and_safe", "child_does_the_work", "privacy_ok",
    ];

    public static Result<RatingsSummary, IReadOnlyList<string>> Summarise(string csv)
    {
        var rows = CsvReader.Read(csv);
        if (rows.Count == 0)
        {
            return Fail(["The ratings file is empty."]);
        }

        var header = rows[0].Select(name => name.Trim().ToLowerInvariant()).ToList();
        var missing = _columns.Where(column => !header.Contains(column)).ToList();
        if (missing.Count > 0)
        {
            return Fail([$"The header is missing: {string.Join(", ", missing)}."]);
        }

        var problems = new List<string>();
        var ratings = new List<Rating>();
        for (var i = 1; i < rows.Count; i++)
        {
            var cells = header.Select((name, column) => (name, value: column < rows[i].Count ? rows[i][column].Trim() : string.Empty))
                .GroupBy(cell => cell.name)
                .ToDictionary(group => group.Key, group => group.First().value);

            if (string.Equals(cells["quest_id"], ExampleId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var rating = ReadRating(cells, i + 1, problems);
            if (rating is not null)
            {
                ratings.Add(rating);
            }
        }

        if (problems.Count > 0)
        {
            return Fail(problems);
        }

        if (ratings.Count == 0)
        {
            return Fail(["There are no ratings yet (the EXAMPLE row is ignored)."]);
        }

        var quests = ratings
            .GroupBy(rating => rating.QuestId, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(Summarise)
            .ToList();
        var usable = quests.Count(quest => quest.Usable);
        var share = (double)usable / quests.Count;
        return Result<RatingsSummary, IReadOnlyList<string>>.Success(
            new RatingsSummary(quests, usable, share, Bar, share >= Bar ? Verdicts.Pass : Verdicts.Fail));
    }

    private static QuestRatingSummary Summarise(IGrouping<string, Rating> group)
    {
        var votes = group.Count(rating => rating.Usable);
        return new QuestRatingSummary(
            group.Key,
            group.Count(),
            votes,
            votes * 2 > group.Count(),
            group.Average(rating => rating.AgeFit),
            group.Average(rating => rating.Fun),
            group.Average(rating => rating.FourPillarsReal),
            group.Average(rating => rating.CheapAndSafe),
            group.Count(rating => !rating.ChildDoesTheWork),
            group.Count(rating => !rating.PrivacyOk));
    }

    private static Rating? ReadRating(Dictionary<string, string> cells, int line, List<string> problems)
    {
        var before = problems.Count;
        string Problem(string column, string expected)
        {
            problems.Add($"Line {line}: {column} must be {expected} (found '{cells[column]}').");
            return string.Empty;
        }

        var questId = cells["quest_id"].Length > 0 ? cells["quest_id"] : Problem("quest_id", "filled in");
        if (cells["rater_role"] is not ("parent" or "teacher"))
        {
            Problem("rater_role", "parent or teacher");
        }

        var usable = YesNo(cells, "usable_without_edits", Problem);
        var childWork = YesNo(cells, "child_does_the_work", Problem);
        var privacy = YesNo(cells, "privacy_ok", Problem);
        var ageFit = Score(cells, "age_fit", Problem);
        var fun = Score(cells, "fun", Problem);
        var pillars = Score(cells, "four_pillars_real", Problem);
        var cheap = Score(cells, "cheap_and_safe", Problem);

        return problems.Count > before ? null : new Rating(questId, usable, ageFit, fun, pillars, cheap, childWork, privacy);
    }

    private static bool YesNo(Dictionary<string, string> cells, string column, Func<string, string, string> problem)
    {
        var value = cells[column].ToLowerInvariant();
        if (value is not ("yes" or "no"))
        {
            problem(column, "yes or no");
        }

        return value == "yes";
    }

    private static int Score(Dictionary<string, string> cells, string column, Func<string, string, string> problem)
    {
        if (int.TryParse(cells[column], NumberStyles.None, CultureInfo.InvariantCulture, out var score) && score is >= 1 and <= 5)
        {
            return score;
        }

        problem(column, "a whole number from 1 to 5");
        return 0;
    }

    private static Result<RatingsSummary, IReadOnlyList<string>> Fail(IReadOnlyList<string> problems) =>
        Result<RatingsSummary, IReadOnlyList<string>>.Failure(problems);

    private sealed record Rating(
        string QuestId,
        bool Usable,
        int AgeFit,
        int Fun,
        int FourPillarsReal,
        int CheapAndSafe,
        bool ChildDoesTheWork,
        bool PrivacyOk);
}
