namespace D010.ProviderSpike;

/// <summary>Dry-run stand-in: returns the S0.2 juice-lab fixture in the asked language. Tests the harness, not a model.</summary>
internal sealed class FakeProvider(string fixturesDirectory) : IChatProvider
{
    public Task<ProviderReply> CompleteAsync(string system, IReadOnlyList<ChatTurn> turns, CancellationToken cancellationToken)
    {
        var file = turns[0].Content.Contains("language: xh", StringComparison.Ordinal) ? "juice-lab-xh.json" : "juice-lab.json";
        var text = File.ReadAllText(Path.Combine(fixturesDirectory, file));
        return Task.FromResult(new ProviderReply(text, 1500, 1200, TimeSpan.FromMilliseconds(5), "end_turn", null));
    }
}
