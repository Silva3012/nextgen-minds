using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.Evals;

/// <summary>
/// Keeps the AI calls of the request that is running, so the runner can attach them to its result.
/// The runner is sequential, so there is no locking. (The GenerateQuest tool has a similar class that is never
/// emptied; the two are tiny and the tool keeps its own so neither project depends on the other.)
/// </summary>
internal sealed class CollectingAiCallLogger : IAiCallLogger
{
    private readonly List<AiCallRecord> _calls = [];

    public void Log(AiCallRecord call) => _calls.Add(call);

    /// <summary>Returns the calls logged since the last drain and forgets them.</summary>
    public IReadOnlyList<AiCallRecord> Drain()
    {
        var drained = _calls.ToList();
        _calls.Clear();
        return drained;
    }
}
