namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// Says which Quest request the AI calls on the current async flow belong to, so their cost can be added up per Quest.
/// An ambient value (it flows with the awaits) because the generation pipeline and the AI providers are shared singletons
/// that, by design, never see an id (<see cref="Modules.Quests.Generation.QuestRequest"/> holds none). The id is a random
/// guid: no child data, no text.
/// </summary>
public static class AiCallCorrelation
{
    private static readonly AsyncLocal<Guid?> _questRequestId = new();

    /// <summary>The Quest request the current flow works for, or null (evals, tools, anything outside a request).</summary>
    public static Guid? CurrentQuestRequestId => _questRequestId.Value;

    /// <summary>Marks the flow as working for <paramref name="questRequestId"/> until the returned scope is disposed.</summary>
    public static IDisposable ForQuestRequest(Guid questRequestId)
    {
        var previous = _questRequestId.Value;
        _questRequestId.Value = questRequestId;
        return new Restore(previous);
    }

    private sealed class Restore(Guid? previous) : IDisposable
    {
        public void Dispose() => _questRequestId.Value = previous;
    }
}
