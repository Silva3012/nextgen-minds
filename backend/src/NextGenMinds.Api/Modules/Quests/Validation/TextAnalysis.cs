using System.Text.RegularExpressions;

using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>Small, deterministic text helpers shared by the rules.</summary>
internal static partial class TextAnalysis
{
    /// <summary>Lower-case, straight apostrophes, single spaces, trimmed.</summary>
    public static string Normalise(string text) => ScanText.Normalise(text);

    /// <summary>Normalise for safety scanning (joiners read as spaces). See <see cref="ScanText.NormaliseForScan"/>.</summary>
    public static string NormaliseForScan(string text) => ScanText.NormaliseForScan(text);

    /// <summary>Lower-case words (letters, digits and inner apostrophes only).</summary>
    public static IReadOnlyList<string> Words(string text) =>
        WordRegex().Matches(Normalise(text)).Select(m => m.Value).ToList();

    /// <summary>Sentences, split after . ! or ? that is followed by a space or the end of the text.</summary>
    public static IReadOnlyList<string> Sentences(string text) =>
        SentenceEndRegex().Split(text).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();

    public static int WordCount(string text) => Words(text).Count;

    /// <summary>
    /// Drops a simple plural ending so "cups" matches "cup" and "berries" matches "berry".
    /// Applied to both sides of a comparison, so it only has to be consistent, not linguistically perfect.
    /// </summary>
    public static string Singular(string word)
    {
        if (word.Length > 4 && word.EndsWith("ies", StringComparison.Ordinal))
        {
            return string.Concat(word.AsSpan(0, word.Length - 3), "y");
        }

        if (word.Length > 3 && word.EndsWith("es", StringComparison.Ordinal)
            && (word.EndsWith("ches", StringComparison.Ordinal) || word.EndsWith("shes", StringComparison.Ordinal)
                || word.EndsWith("xes", StringComparison.Ordinal) || word.EndsWith("sses", StringComparison.Ordinal)))
        {
            return word[..^2];
        }

        if (word.Length > 2 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal))
        {
            return word[..^1];
        }

        return word;
    }

    /// <summary>Normalises a phrase and singularises its last word ("Plastic Cups" becomes "plastic cup").</summary>
    public static string NormaliseItem(string item)
    {
        var words = Words(item).ToList();
        if (words.Count == 0)
        {
            return string.Empty;
        }

        words[^1] = Singular(words[^1]);
        return string.Join(' ', words);
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:'[\p{L}]+)*")]
    private static partial Regex WordRegex();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEndRegex();
}
