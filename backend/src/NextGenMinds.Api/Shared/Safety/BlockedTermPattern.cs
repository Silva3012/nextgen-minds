using System.Text.RegularExpressions;

namespace NextGenMinds.Api.Shared.Safety;

/// <summary>
/// How a blocked or knife term is matched: whole word, with a simple plural or verb ending, on text that went through
/// <see cref="ScanText.NormaliseForScan"/>. One definition, so the Quest rule and the child's free text agree.
/// </summary>
internal static class BlockedTermPattern
{
    public static Regex Create(string term) =>
        new(
            @"(?<![\p{L}\p{N}])" + Regex.Escape(ScanText.NormaliseForScan(term)).Replace(@"\ ", @"\s+", StringComparison.Ordinal) + @"(?:s|es|ed|ing)?(?![\p{L}\p{N}])",
            RegexOptions.CultureInvariant | RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));
}
