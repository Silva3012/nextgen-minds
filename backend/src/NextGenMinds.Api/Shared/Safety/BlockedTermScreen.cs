using System.Text.RegularExpressions;

namespace NextGenMinds.Api.Shared.Safety;

/// <summary>
/// Checks free text a child types (Quest "something you noticed", mission reflection) against the blocked-activity terms,
/// with the same data and matching as the Quest rule <c>BlockedActivitiesRule</c>. A cross-module safety rule, so it lives in Shared.
/// </summary>
public sealed class BlockedTermScreen
{
    private readonly IReadOnlyList<Regex> _blocked;

    public BlockedTermScreen(IEnumerable<string> blockedTerms)
    {
        _blocked = blockedTerms.Select(BlockedTermPattern.Create).ToList();
    }

    /// <summary>True when the text names no blocked activity.</summary>
    public bool IsAllowed(string text)
    {
        var scanned = ScanText.NormaliseForScan(text);
        return !_blocked.Any(pattern => pattern.IsMatch(scanned));
    }
}
