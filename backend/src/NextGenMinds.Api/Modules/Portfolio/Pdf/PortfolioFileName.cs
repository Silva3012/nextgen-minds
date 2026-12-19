using System.Globalization;
using System.Text;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>The download name: <c>portfolio-&lt;name-slug&gt;-&lt;yyyy-MM-dd&gt;.pdf</c>. Only lower-case letters, digits and dashes, so it is safe in a header.</summary>
public static class PortfolioFileName
{
    private const string _fallbackSlug = "child";

    public static string For(string displayName, DateOnly madeOn) =>
        $"portfolio-{Slug(displayName)}-{madeOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.pdf";

    /// <summary>Lower-case letters, digits and dashes only; <paramref name="fallback"/> when nothing is left.</summary>
    internal static string Slug(string name, string fallback = _fallbackSlug)
    {
        var slug = new StringBuilder();
        foreach (var ch in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue; // "Zoë" becomes "Zoe"
            }

            if (ch is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                slug.Append(ch);
            }
            else if (ch is >= 'A' and <= 'Z')
            {
                slug.Append(char.ToLowerInvariant(ch));
            }
            else if (slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        var result = slug.ToString().Trim('-');
        return result.Length == 0 ? fallback : result;
    }
}
