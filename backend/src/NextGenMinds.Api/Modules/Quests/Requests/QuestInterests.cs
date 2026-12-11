namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>The fixed list of interests a child can pick. The key travels in the API; the display word goes to the prompt.</summary>
public static class QuestInterests
{
    public const int MaxPicked = 3;

    private static readonly Dictionary<string, string> _words = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["football"] = "Football",
        ["music"] = "Music",
        ["animals"] = "Animals",
        ["food"] = "Food",
        ["fashion"] = "Fashion",
        ["gaming"] = "Gaming",
        ["space"] = "Space",
        ["nature"] = "Nature",
    };

    public static IReadOnlyCollection<string> Keys => _words.Keys;

    public static bool IsKnown(string key) => _words.ContainsKey(key);

    /// <summary>The word for a known key, as the prompt shows it.</summary>
    public static string DisplayWord(string key) => _words[key];
}
