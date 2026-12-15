using System.Text;
using System.Text.RegularExpressions;

namespace NextGenMinds.Api.Shared.Safety;

/// <summary>
/// Spots an email address or a web link in free text. Shared by the child's reflection screen and the parent's rating
/// comment, so both refuse the same things. It cannot catch every way of spelling one out (for example "at gmail dot com").
/// </summary>
public static partial class ContactDetails
{
    /// <summary>True when the text has an "@" or something that looks like a link or web address.</summary>
    public static bool ContainsEmailOrLink(string text)
    {
        // Compatibility normalisation folds full-width "@" and letters to plain ones before we look.
        var folded = text.Normalize(NormalizationForm.FormKC);
        return folded.Contains('@', StringComparison.Ordinal) || LinkPattern().IsMatch(folded);
    }

    [GeneratedRegex(
        @"(https?:|www\.|://)|\b[\p{L}\p{N}-]+\.(com|net|org|edu|gov|info|biz|xyz|online|site|link|app|dev|io|me|ly|gg|tv|co|za|uk)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LinkPattern();
}
