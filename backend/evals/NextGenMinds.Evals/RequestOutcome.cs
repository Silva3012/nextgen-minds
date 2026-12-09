using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.Evals;

/// <summary>What happened for one request: the Quest or the failure, and every AI call it took.</summary>
internal sealed record RequestOutcome(
    EvalRequest Request,
    Quest? Quest,
    QuestGenerationFailure? Failure,
    IReadOnlyList<AiCallRecord> Calls,
    BlockedDraft? BlockedDraft = null)
{
    /// <summary>The pipeline returned a Quest (valid, fits the request, safe). Raters judge these without edits.</summary>
    public bool Passed => Quest is not null;

    /// <summary>The generator calls, one per attempt, in order.</summary>
    public IReadOnlyList<AiCallRecord> Attempts { get; } =
        Calls.Where(call => call.Purpose == AiPurposes.QuestGeneration).ToList();

    /// <summary>Passed without needing a retry.</summary>
    public bool PassedFirstAttempt => Passed && Attempts.Count == 1;

    public decimal CostUsd => Calls.Sum(call => call.CostUsd);

    /// <summary>Total time spent in AI calls for this request.</summary>
    public TimeSpan Latency => TimeSpan.FromTicks(Calls.Sum(call => call.Latency.Ticks));
}
