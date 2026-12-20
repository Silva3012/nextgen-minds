using System.Globalization;
using System.Text;

namespace NextGenMinds.Evals;

/// <summary>
/// Writes the pilot ratings as CSV (RFC 4180). The columns are <c>quest_id,quest_title,stars,comment,rated_on</c>, a sibling of
/// <c>ratings.csv</c>: a family gives stars and words, not the eight rater questions, so the <c>--ratings</c> summary does not read it.
/// </summary>
internal static class PilotRatingsCsv
{
    public const string Header = "quest_id,quest_title,stars,comment,rated_on";

    private const string _removedQuest = "(Quest no longer exists)";

    /// <returns>The CSV text and how many comments were withheld by <see cref="RatingCommentScreen"/>.</returns>
    public static (string Text, int Withheld) Render(IEnumerable<PilotRating> ratings)
    {
        var builder = new StringBuilder(Header).Append('\n');
        var withheld = 0;
        foreach (var rating in ratings)
        {
            var comment = RatingCommentScreen.Screen(rating.Comment);
            if (comment == RatingCommentScreen.Withheld)
            {
                withheld++;
            }

            builder
                .Append(rating.QuestId.ToString()).Append(',')
                .Append(Cell(rating.QuestTitle ?? _removedQuest)).Append(',')
                .Append(rating.Stars.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(Cell(comment)).Append(',')
                .Append(rating.RatedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('\n');
        }

        return (builder.ToString(), withheld);
    }

    // Quote when needed. A cell that starts like a spreadsheet formula gets a leading apostrophe, so opening the file in Excel
    // can never run a parent's words as a formula.
    private static string Cell(string value)
    {
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            value = "'" + value;
        }

        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : value;
    }
}
