namespace D010.ProviderSpike;

/// <summary>Dry-run stand-in: returns the S0.2 juice-lab fixture. Tests the harness, not a model.</summary>
internal sealed class FakeProvider(string fixturesDirectory) : IChatProvider
{
    public Task<ProviderReply> CompleteAsync(string system, IReadOnlyList<ChatTurn> turns, CancellationToken cancellationToken)
    {
        var text = File.ReadAllText(Path.Combine(fixturesDirectory, "juice-lab.json"));
        return Task.FromResult(new ProviderReply(text, 1500, 1200, TimeSpan.FromMilliseconds(5), "end_turn", null));
    }
}
