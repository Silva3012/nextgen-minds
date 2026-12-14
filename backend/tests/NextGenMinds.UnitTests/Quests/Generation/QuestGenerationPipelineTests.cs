using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.UnitTests.Quests.Generation;

public sealed class QuestGenerationPipelineTests
{
    private static readonly QuestRequest _request = new(["music", "food"], 6, 45);

    private readonly RecordingCallLogger _calls = new();

    private static string ValidJson() => QuestFixtures.Json("juice-lab-v2.json");

    // Breaks the "exactly one Show mission, last" rule in a way the real validator reports.
    private static string InvalidJson()
    {
        var quest = JsonNode.Parse(ValidJson())!.AsObject();
        quest["missions"]!.AsArray().RemoveAt(quest["missions"]!.AsArray().Count - 1);
        return quest.ToJsonString();
    }

    private QuestGenerationPipeline Pipeline(FakeQuestGenerator generator, FakeSafetyReviewer reviewer) => new(
        generator,
        reviewer,
        QuestFixtures.Validator(),
        new RequestFidelityCheck(),
        _calls,
        QuestFixtures.Data,
        QuestFixtures.DefaultOptions,
        NullLogger<QuestGenerationPipeline>.Instance);

    [Fact]
    public async Task GenerateAsync_ValidFirstDraftAndSafe_ReturnsTheQuest()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(ValidJson()));
        var reviewer = FakeSafetyReviewer.Safe();

        var result = await Pipeline(generator, reviewer).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(QuestFixtures.JuiceLabV2().Title, result.Value.Title);
        Assert.Single(generator.Requests);
        Assert.Equal(1, reviewer.Calls);
    }

    [Fact]
    public async Task GenerateAsync_AnyRequest_AsksForEnglishWithTheRequestAndRuleData()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(ValidJson()));

        await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        var sent = generator.Requests[0];
        Assert.Equal("en", sent.Language);
        Assert.Equal(["music", "food"], sent.Interests);
        Assert.Equal(6, sent.Sessions);
        Assert.Equal(45, sent.MinutesPerSession);
        Assert.Equal("9-12", sent.AgeBand);
        Assert.Null(sent.Rejected);
        Assert.Contains(QuestFixtures.Data.MaterialAllowlist.First(), sent.RuleValues["allowlist"], StringComparison.Ordinal);
        Assert.Equal("50", sent.RuleValues["maxTotalCostZar"]);
    }

    [Fact]
    public async Task GenerateAsync_InvalidThenValid_RetriesWithTheReasonsAndSucceeds()
    {
        var bad = InvalidJson();
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(bad), FakeQuestGenerator.Draft(ValidJson()));

        var result = await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, generator.Requests.Count);
        var retry = generator.Requests[1].Rejected;
        Assert.NotNull(retry);
        Assert.Equal(bad, retry.Json);
        Assert.NotEmpty(retry.Problems);
        Assert.All(retry.Problems, line => Assert.StartsWith("[", line, StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenerateAsync_SchemaV1DraftThenV2_RejectsTheV1DraftAndAcceptsTheRetry()
    {
        var v1 = QuestFixtures.Json("juice-lab.json");
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(v1), FakeQuestGenerator.Draft(ValidJson()));

        var result = await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, generator.Requests.Count);
        Assert.Equal(2, result.Value.SchemaVersion);
        var retry = generator.Requests[1].Rejected;
        Assert.NotNull(retry);
        Assert.Equal(v1, retry.Json);
        Assert.Contains(retry.Problems, line => line.StartsWith("[schema.unsupportedVersion]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenerateAsync_ThreeInvalidDrafts_FailsWithInvalidAfterRetries()
    {
        var generator = new FakeQuestGenerator(
            FakeQuestGenerator.Draft(InvalidJson()),
            FakeQuestGenerator.Draft(InvalidJson()),
            FakeQuestGenerator.Draft(InvalidJson()));
        var reviewer = FakeSafetyReviewer.Safe();

        var result = await Pipeline(generator, reviewer).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestGenerationErrorCodes.InvalidAfterRetries, result.Error.Code);
        Assert.NotEmpty(result.Error.Reasons);
        Assert.Equal(3, generator.Requests.Count);
        Assert.Equal(0, reviewer.Calls);
    }

    [Fact]
    public async Task GenerateAsync_UnsafeVerdict_FailsWithUnsafeAndTheConcerns()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(ValidJson()));
        var reviewer = FakeSafetyReviewer.With(new SafetyVerdict(false, ["Mission m2 uses a hot stove with no adult."]));

        var result = await Pipeline(generator, reviewer).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestGenerationErrorCodes.Unsafe, result.Error.Code);
        Assert.Equal(["Mission m2 uses a hot stove with no adult."], result.Error.Reasons);
        Assert.Single(generator.Requests);
    }

    [Fact]
    public async Task GenerateAsync_SafeVerdictButConcernsListed_IsNotASuccess()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(ValidJson()));
        var reviewer = FakeSafetyReviewer.With(new SafetyVerdict(true, ["The jingle step is vague."]));

        var result = await Pipeline(generator, reviewer).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestGenerationErrorCodes.Unsafe, result.Error.Code);
    }

    [Fact]
    public async Task GenerateAsync_EveryAttemptTimesOut_FailsWithProviderFailedWithoutThrowing()
    {
        var generator = new FakeQuestGenerator(
            FakeQuestGenerator.Failed(),
            FakeQuestGenerator.Failed(),
            FakeQuestGenerator.Failed());
        var reviewer = FakeSafetyReviewer.Safe();

        var result = await Pipeline(generator, reviewer).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestGenerationErrorCodes.ProviderFailed, result.Error.Code);
        Assert.Equal(3, result.Error.Reasons.Count);
        Assert.Equal(0, reviewer.Calls);
    }

    [Fact]
    public async Task GenerateAsync_FailedAttemptThenValid_UsesUpAnAttemptAndSucceeds()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Failed(), FakeQuestGenerator.Draft(ValidJson()));

        var result = await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, generator.Requests.Count);
        Assert.Null(generator.Requests[1].Rejected);
    }

    [Fact]
    public async Task GenerateAsync_InvalidThenTimeouts_FailsWithInvalidAfterRetriesKeepingBothReasons()
    {
        var generator = new FakeQuestGenerator(
            FakeQuestGenerator.Draft(InvalidJson()),
            FakeQuestGenerator.Failed(),
            FakeQuestGenerator.Failed());

        var result = await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        Assert.Equal(QuestGenerationErrorCodes.InvalidAfterRetries, result.Error.Code);
        Assert.Contains(result.Error.Reasons, reason => reason.StartsWith("Attempt 2:", StringComparison.Ordinal));
        Assert.Contains(result.Error.Reasons, reason => reason.StartsWith('['));
        // The retry after the timeout still carries the last rejected draft.
        Assert.NotNull(generator.Requests[2].Rejected);
    }

    [Fact]
    public async Task GenerateAsync_SafetyReviewFails_FailsWithProviderFailed()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(ValidJson()));

        var result = await Pipeline(generator, FakeSafetyReviewer.Failing()).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestGenerationErrorCodes.ProviderFailed, result.Error.Code);
    }

    [Fact]
    public async Task GenerateAsync_SafeFirstTime_LogsBothCalls()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(ValidJson()));

        await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        Assert.Collection(
            _calls.Calls,
            first =>
            {
                Assert.Equal(AiPurposes.QuestGeneration, first.Purpose);
                Assert.Equal(AiCallOutcomes.Succeeded, first.Outcome);
            },
            second =>
            {
                Assert.Equal(AiPurposes.SafetyReview, second.Purpose);
                Assert.Equal(AiCallOutcomes.Succeeded, second.Outcome);
            });
    }

    [Fact]
    public async Task GenerateAsync_RetryTimeoutAndUnsafe_LogsEveryCallWithItsOutcome()
    {
        var generator = new FakeQuestGenerator(
            FakeQuestGenerator.Draft(InvalidJson()),
            FakeQuestGenerator.Failed(),
            FakeQuestGenerator.Draft(ValidJson()));
        var reviewer = FakeSafetyReviewer.With(new SafetyVerdict(false, ["Not safe."]));

        await Pipeline(generator, reviewer).GenerateAsync(_request, CancellationToken.None);

        Assert.Equal(
            [AiCallOutcomes.Rejected, AiCallOutcomes.Timeout, AiCallOutcomes.Succeeded, AiCallOutcomes.Unsafe],
            _calls.Calls.Select(call => call.Outcome).ToList());
        Assert.All(_calls.Calls, call => Assert.Equal("v1", call.PromptVersion));
    }

    [Fact]
    public async Task GenerateAsync_ThreeInvalidDrafts_LogsAllThreeCalls()
    {
        var generator = new FakeQuestGenerator(
            FakeQuestGenerator.Draft(InvalidJson()),
            FakeQuestGenerator.Draft(InvalidJson()),
            FakeQuestGenerator.Draft(InvalidJson()));

        await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        Assert.Equal(3, _calls.Calls.Count);
        Assert.All(_calls.Calls, call => Assert.Equal(AiCallOutcomes.Rejected, call.Outcome));
    }

    [Fact]
    public async Task GenerateAsync_QuestChangesTheSessions_IsRejectedAndRetriedWithTheReason()
    {
        // 6 sessions in the Quest, 5 asked for: it passes every Quest rule but is not what was asked for.
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(ValidJson()), FakeQuestGenerator.Draft(ValidJson()), FakeQuestGenerator.Draft(ValidJson()));
        var reviewer = FakeSafetyReviewer.Safe();

        var result = await Pipeline(generator, reviewer).GenerateAsync(new QuestRequest(["music", "food"], 5, 45), CancellationToken.None);

        Assert.Equal(QuestGenerationErrorCodes.InvalidAfterRetries, result.Error.Code);
        Assert.Equal(3, generator.Requests.Count);
        var line = Assert.Single(generator.Requests[1].Rejected!.Problems);
        Assert.StartsWith("[request.sessionsChanged] sessions:", line, StringComparison.Ordinal);
        Assert.Equal(0, reviewer.Calls);
    }

    [Fact]
    public async Task GenerateAsync_FidelityMismatchThenMatch_SucceedsOnTheSecondAttemptAndLogsTheCode()
    {
        var quest = JsonNode.Parse(ValidJson())!.AsObject();
        quest["minutesPerSession"] = 50;
        var generator = new FakeQuestGenerator(
            FakeQuestGenerator.Draft(quest.ToJsonString()),
            FakeQuestGenerator.Draft(ValidJson()));

        var result = await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, generator.Requests.Count);
        Assert.StartsWith("[request.minutesChanged]", Assert.Single(generator.Requests[1].Rejected!.Problems), StringComparison.Ordinal);
        Assert.Equal([RequestFidelityCheck.MinutesChanged], _calls.Calls[0].RejectionCodes);
        Assert.Empty(_calls.Calls[1].RejectionCodes);
    }

    [Fact]
    public async Task GenerateAsync_ValidatorRejectsTheDraft_LogsTheRuleCodesOnTheCall()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(InvalidJson()), FakeQuestGenerator.Draft(ValidJson()));

        await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(_request, CancellationToken.None);

        var rejected = _calls.Calls[0];
        Assert.Equal(AiCallOutcomes.Rejected, rejected.Outcome);
        Assert.NotEmpty(rejected.RejectionCodes);
        Assert.All(rejected.RejectionCodes, code => Assert.DoesNotContain(' ', code));
        Assert.Empty(_calls.Calls[1].RejectionCodes);
    }
}
