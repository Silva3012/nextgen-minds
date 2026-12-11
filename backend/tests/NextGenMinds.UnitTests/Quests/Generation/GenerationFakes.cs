using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.UnitTests.Quests.Generation;

/// <summary>Plays back scripted replies and remembers each request, like the real generator would see them.</summary>
internal sealed class FakeQuestGenerator(params Result<AiOutput<string>, AiFailure>[] replies) : IQuestGenerator
{
    private readonly Queue<Result<AiOutput<string>, AiFailure>> _replies = new(replies);

    public List<QuestDraftRequest> Requests { get; } = [];

    public Task<Result<AiOutput<string>, AiFailure>> GenerateAsync(QuestDraftRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(_replies.Dequeue());
    }

    public static Result<AiOutput<string>, AiFailure> Draft(string json) =>
        Result<AiOutput<string>, AiFailure>.Success(new AiOutput<string>(json, Call(AiPurposes.QuestGeneration)));

    public static Result<AiOutput<string>, AiFailure> Failed(string outcome = AiCallOutcomes.Timeout) =>
        Result<AiOutput<string>, AiFailure>.Failure(
            new AiFailure("The AI provider took too long to answer.", Call(AiPurposes.QuestGeneration, outcome)));

    public static AiCallRecord Call(string purpose, string outcome = AiCallOutcomes.Succeeded) =>
        new(purpose, "v1", "test-model", 100, 50, 0.001m, TimeSpan.FromMilliseconds(10), outcome);
}

internal sealed class FakeSafetyReviewer(Result<AiOutput<SafetyVerdict>, AiFailure> reply) : ISafetyReviewer
{
    public int Calls { get; private set; }

    public string? ReviewedJson { get; private set; }

    public Task<Result<AiOutput<SafetyVerdict>, AiFailure>> ReviewAsync(
        string questJson,
        IReadOnlyDictionary<string, string> ruleValues,
        CancellationToken cancellationToken)
    {
        Calls++;
        ReviewedJson = questJson;
        return Task.FromResult(reply);
    }

    public static FakeSafetyReviewer Safe() => With(new SafetyVerdict(true, []));

    public static FakeSafetyReviewer With(SafetyVerdict verdict) => new(
        Result<AiOutput<SafetyVerdict>, AiFailure>.Success(
            new AiOutput<SafetyVerdict>(verdict, FakeQuestGenerator.Call(AiPurposes.SafetyReview))));

    public static FakeSafetyReviewer Failing() => new(
        Result<AiOutput<SafetyVerdict>, AiFailure>.Failure(
            new AiFailure("The AI provider returned an error (HTTP 500).", FakeQuestGenerator.Call(AiPurposes.SafetyReview, AiCallOutcomes.ProviderError))));
}

internal sealed class RecordingCallLogger : IAiCallLogger
{
    public List<AiCallRecord> Calls { get; } = [];

    public Task LogAsync(AiCallRecord call, CancellationToken cancellationToken)
    {
        Calls.Add(call);
        return Task.CompletedTask;
    }
}
