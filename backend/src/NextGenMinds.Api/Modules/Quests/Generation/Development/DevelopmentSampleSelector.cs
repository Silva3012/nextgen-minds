using System.Text;

namespace NextGenMinds.Api.Modules.Quests.Generation.Development;

/// <summary>
/// Picks the sample Quest for a request. A sample whose keywords match the most interests wins (earlier sample on a tie).
/// With no match it falls back to a stable hash of the interests, so the same request always gets the same sample.
/// </summary>
internal static class DevelopmentSampleSelector
{
    public static DevelopmentSample Select(IReadOnlyList<string> interests)
    {
        var samples = DevelopmentSamples.All;
        var words = interests.SelectMany(Words).ToHashSet(StringComparer.Ordinal);

        var best = samples
            .Select(sample => (Sample: sample, Score: sample.Keywords.Count(words.Contains)))
            .MaxBy(x => x.Score);

        return best.Score > 0 ? best.Sample : samples[(int)(StableHash(interests) % (uint)samples.Count)];
    }

    private static IEnumerable<string> Words(string interest) =>
        interest.ToLowerInvariant().Split([' ', ',', '.', '-', '\'', '"'], StringSplitOptions.RemoveEmptyEntries);

    // FNV-1a over the lowercased interests. string.GetHashCode is randomised per process, so it cannot be used here.
    private static uint StableHash(IReadOnlyList<string> interests)
    {
        var hash = 2166136261u;
        foreach (var b in Encoding.UTF8.GetBytes(string.Join('|', interests).ToLowerInvariant()))
        {
            hash = (hash ^ b) * 16777619u;
        }

        return hash;
    }
}
