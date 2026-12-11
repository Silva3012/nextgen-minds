using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Generation.Development;

/// <summary>The <c>Ai:Provider = Fake</c> safety reviewer: finds no concerns. It only ever sees the Quest above.</summary>
public sealed class DevelopmentSafetyReviewer : ISafetyReviewer
{
    public Task<Result<AiOutput<SafetyVerdict>, AiFailure>> ReviewAsync(
        string questJson,
        IReadOnlyDictionary<string, string> ruleValues,
        CancellationToken cancellationToken)
    {
        var call = new AiCallRecord(
            AiPurposes.SafetyReview, "dev", DevelopmentQuestGenerator.ModelName, 0, 0, 0m, TimeSpan.Zero, AiCallOutcomes.Succeeded);
        return Task.FromResult(Result<AiOutput<SafetyVerdict>, AiFailure>.Success(
            new AiOutput<SafetyVerdict>(new SafetyVerdict(true, []), call)));
    }
}
