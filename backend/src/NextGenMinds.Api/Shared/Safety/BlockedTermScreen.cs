using System.Text.RegularExpressions;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>
/// Checks "something you noticed" against the blocked-activity terms before any AI call, with the same data and the same
/// matching as <see cref="Validation.Rules.BlockedActivitiesRule"/>.
/// </summary>
public sealed class NoticedTextScreen
{
    private readonly IReadOnlyList<Regex> _blocked;

    public NoticedTextScreen(QuestRuleData data)
    {
        _blocked = data.BlockedTerms.Select(BlockedTermPattern.Create).ToList();
    }

    /// <summary>True when the text names no blocked activity.</summary>
    public bool IsAllowed(string text)
    {
        var scanned = TextAnalysis.NormaliseForScan(text);
        return !_blocked.Any(pattern => pattern.IsMatch(scanned));
    }
}
