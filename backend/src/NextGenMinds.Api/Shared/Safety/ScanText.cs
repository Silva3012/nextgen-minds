using System.Text;
using System.Text.RegularExpressions;

namespace NextGenMinds.Api.Shared.Safety;

/// <summary>How text is made comparable before it is scanned for blocked terms. One definition for every module.</summary>
internal static partial class ScanText
{
    /// <summary>Lower-case, straight apostrophes, single spaces, trimmed.</summary>
    public static string Normalise(string text) =>
        WhitespaceRegex().Replace(
            FormatCharRegex().Replace(text.Normalize(NormalizationForm.FormKC), string.Empty).Replace('’', '\'').ToLowerInvariant(),
            " ").Trim();

    /// <summary>
    /// Normalise for safety scanning: also treats joiners (- _ / and dash variants) as spaces,
    /// so "plug-in" and "Craft-knife" read like "plug in" and "craft knife".
    /// </summary>
    public static string NormaliseForScan(string text) =>
        WhitespaceRegex().Replace(JoinerRegex().Replace(Normalise(text), " "), " ").Trim();

    [GeneratedRegex(@"\p{Cf}")]
    private static partial Regex FormatCharRegex();

    [GeneratedRegex(@"[-_/\\\u2010-\u2015\u2212]")]
    private static partial Regex JoinerRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
