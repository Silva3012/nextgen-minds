using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Evals;

using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Evals;

/// <summary>One scripted answer of the fake pipeline: the result, and the AI calls it "made".</summary>
internal sealed record Step(Result<Quest, QuestGenerationFailure> Result, IReadOnlyList<AiCallRecord> Calls);

/// <summary>Plays back scripted answers in order and logs their calls to the collecting logger, like the real pipeline does.</summary>
internal sealed class ScriptedPipeline(CollectingAiCallLogger logger, params Step[] steps) : IQuestGenerationPipeline
{
    private readonly Queue<Step> _steps = new(steps);

    public List<QuestRequest> Requests { get; } = [];

    /// <summary>Runs after each request is answered (for example, to cancel mid-run).</summary>
    public Action? AfterRequest { get; set; }

    public async Task<Result<Quest, QuestGenerationFailure>> GenerateAsync(QuestRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        var step = _steps.Dequeue();
        foreach (var call in step.Calls)
        {
            await logger.LogAsync(call, cancellationToken);
        }

        AfterRequest?.Invoke();
        return step.Result;
    }
}

internal static class EvalData
{
    public static EvalRequest Request(string id = "football-music", int sessions = 6, int minutes = 45) =>
        new(id, "a reason", ["music", "food"], sessions, minutes);

    public static AiCallRecord Call(
        string purpose = AiPurposes.QuestGeneration,
        string outcome = AiCallOutcomes.Succeeded,
        decimal cost = 0.002m,
        double seconds = 10,
        params string[] codes) =>
        new(purpose, "v1", "test-model", 100, 50, cost, TimeSpan.FromSeconds(seconds), outcome) { RejectionCodes = codes };

    /// <summary>A Quest that passed: one generator call and one safety review.</summary>
    public static Step Pass(decimal cost = 0.002m, double seconds = 10) => new(
        Result<Quest, QuestGenerationFailure>.Success(QuestFixtures.JuiceLabV2()),
        [Call(cost: cost / 2, seconds: seconds / 2), Call(AiPurposes.SafetyReview, cost: cost / 2, seconds: seconds / 2)]);

    /// <summary>A Quest that passed on the second attempt after the first was rejected with the given codes.</summary>
    public static Step PassAfterRetry(params string[] firstAttemptCodes) => new(
        Result<Quest, QuestGenerationFailure>.Success(QuestFixtures.JuiceLabV2()),
        [
            Call(outcome: AiCallOutcomes.Rejected, codes: firstAttemptCodes),
            Call(),
            Call(AiPurposes.SafetyReview),
        ]);

    public static Step Fail(string code, decimal cost = 0.003m, IReadOnlyList<string>? reasons = null, params AiCallRecord[] calls) => new(
        Result<Quest, QuestGenerationFailure>.Failure(new QuestGenerationFailure(code, "It failed.", reasons ?? ["a reason"])),
        calls.Length > 0 ? calls : [Call(cost: cost)]);
}
