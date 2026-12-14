using System.Text;
using System.Text.RegularExpressions;
using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// Screens "What surprised you?" like "something I noticed" (blocked activity terms, shared with the Quest request screen),
/// and also refuses digits, email addresses and links, so a child cannot type a phone number, an address or a website.
/// It cannot catch every way of spelling these out (for example "at gmail dot com"); parents see everything in M4.
/// </summary>
public sealed partial class ReflectionScreen(NoticedTextScreen blockedTerms)
{
    /// <summary>The field code to answer with, or null when the text is fine.</summary>
    public string? Check(string text)
    {
        // Compatibility normalisation folds full-width digits and "@" to plain ones before we look.
        var folded = text.Normalize(NormalizationForm.FormKC);
        if (folded.Any(char.IsDigit) || folded.Contains('@', StringComparison.Ordinal) || LinkPattern().IsMatch(folded))
        {
            return EvidenceErrorCodes.ReflectionPersonalDetails;
        }

        return blockedTerms.IsAllowed(text) ? null : EvidenceErrorCodes.ReflectionNotAllowed;
    }

    [GeneratedRegex(
        @"(https?:|www\.|://)|\b[\p{L}\p{N}-]+\.(com|net|org|edu|gov|info|biz|xyz|online|site|link|app|dev|io|me|ly|gg|tv|co|za|uk)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LinkPattern();
}
