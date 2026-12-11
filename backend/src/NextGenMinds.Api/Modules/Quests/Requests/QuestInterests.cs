namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>The fixed list of interests a child can pick. The key travels in the API; the display word goes to the prompt.</summary>
public static class QuestInterests
{
    public const int MaxPicked = 3;

    // Order is the display order of the full list; the page shows a random 8 of these.
    private static readonly (string Key, string Word)[] _all =
    [
        ("football", "Football"),
        ("music", "Music"),
        ("animals", "Animals"),
        ("food", "Food"),
        ("fashion", "Fashion"),
        ("gaming", "Gaming"),
        ("space", "Space"),
        ("nature", "Nature"),
        ("drawing", "Drawing"),
        ("dance", "Dance"),
        ("cars", "Cars"),
        ("robots", "Robots"),
        ("dinosaurs", "Dinosaurs"),
        ("oceans", "Oceans"),
        ("weather", "Weather"),
        ("gardening", "Gardening"),
        ("insects", "Insects"),
        ("comics", "Comics"),
        ("stories", "Stories"),
        ("puzzles", "Puzzles"),
        ("cricket", "Cricket"),
        ("netball", "Netball"),
        ("inventions", "Inventions"),
        ("birds", "Birds"),
    ];

    private static readonly Dictionary<string, string> _words = _all.ToDictionary(i => i.Key, i => i.Word, StringComparer.Ordinal);

    /// <summary>Every interest a child can pick, in display order.</summary>
    public static IReadOnlyList<InterestOption> All { get; } = [.. _all.Select(i => new InterestOption(i.Key, i.Word))];

    public static IReadOnlyCollection<string> Keys => _words.Keys;

    public static bool IsKnown(string key) => _words.ContainsKey(key);

    /// <summary>The word for a known key, as the prompt shows it.</summary>
    public static string DisplayWord(string key) => _words[key];
}
