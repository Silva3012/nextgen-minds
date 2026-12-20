using System.Text.RegularExpressions;
using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.Evals;

/// <summary>
/// Screens a parent's comment once more before it leaves the database (D-031). The app already refuses emails and links when the
/// comment is saved; the export also withholds anything that looks like a phone number, because digits are allowed there.
/// A comment that looks like contact details is withheld whole, not edited, so no half of it can leak.
/// </summary>
internal static partial class RatingCommentScreen
{
    public const string Withheld = "[comment withheld: it looked like contact details]";

    /// <summary>The comment to export: trimmed, or <see cref="Withheld"/>, or empty.</summary>
    public static string Screen(string? comment)
    {
        var text = comment?.Trim() ?? string.Empty;
        return text.Length > 0 && (ContactDetails.ContainsEmailOrLink(text) || PhonePattern().IsMatch(text)) ? Withheld : text;
    }

    // Seven or more digits, with spaces, dots, dashes, brackets or a leading + between them: 082 123 4567, +27 82 123 4567.
    [GeneratedRegex(@"\+?\d(?:[\s.\-()]?\d){6,}", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();
}
