using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using NextGenMinds.Api.Modules.Quests.Generation.Development;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>
/// Stands in for the generator in the API. By default it behaves like the Development one; a test can set
/// <see cref="Behavior"/> to fail, to wait, or to count calls. It remembers every request it was asked for.
/// </summary>
internal sealed class ScriptedQuestGenerator : IQuestGenerator
{
    private readonly DevelopmentQuestGenerator _default = new();

    public Func<QuestDraftRequest, Task<Result<AiOutput<string>, AiFailure>>>? Behavior { get; set; }

    public ConcurrentQueue<QuestDraftRequest> Seen { get; } = new();

    public void Reset()
    {
        Behavior = null;
        Seen.Clear();
    }

    /// <summary>What the Development generator answers, for a scripted behaviour that only wants to delay or count.</summary>
    public Task<Result<AiOutput<string>, AiFailure>> Default(QuestDraftRequest request) =>
        _default.GenerateAsync(request, CancellationToken.None);

    public Task<Result<AiOutput<string>, AiFailure>> GenerateAsync(QuestDraftRequest request, CancellationToken cancellationToken)
    {
        Seen.Enqueue(request);
        return Behavior is null ? _default.GenerateAsync(request, cancellationToken) : Behavior(request);
    }

    /// <summary>
    /// Makes the generator answer with a schema v1 Quest (no coach questions), like every Quest made before S3.3.
    /// </summary>
    public void AnswerWithSchemaV1() => Behavior = async request =>
    {
        var reply = await Default(request);
        var quest = JsonNode.Parse(reply.Value.Value)!.AsObject();
        quest["schemaVersion"] = 1;
        foreach (var mission in quest["missions"]!.AsArray())
        {
            mission!.AsObject().Remove("coachQuestion");
        }

        return Result<AiOutput<string>, AiFailure>.Success(reply.Value with { Value = quest.ToJsonString() });
    };

    public static Result<AiOutput<string>, AiFailure> ProviderTimeout() =>
        Result<AiOutput<string>, AiFailure>.Failure(new AiFailure(
            "The AI provider took too long to answer.",
            new AiCallRecord(AiPurposes.QuestGeneration, "v1", "test-model", 0, 0, 0.001m, TimeSpan.FromMilliseconds(5), AiCallOutcomes.Timeout)));
}
