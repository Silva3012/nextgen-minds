using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Evals;

using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Evals;

public sealed class SummaryBuilderTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 10, 8, 30, 15, TimeSpan.Zero);

    private static async Task<EvalSummary> BuildAsync(int planned, params Step[] steps)
    {
        var logger = new CollectingAiCallLogger();
        var requests = Enumerable.Range(1, steps.Length).Select(i => EvalData.Request($"r{i}")).ToList();
        var run = await new EvalRunner(new ScriptedPipeline(logger, steps), logger).RunAsync(requests, 100m, null, CancellationToken.None);
        return SummaryBuilder.Build(new RunInfo("test-model", _now, planned), run);
    }

    private static Step[] Passes(int count) => Enumerable.Range(0, count).Select(_ => EvalData.Pass()).ToArray();

    [Fact]
    public async Task Build_EightOfTenPass_IsPassAtTheBar()
    {
        var summary = await BuildAsync(10, [.. Passes(8), EvalData.Fail(QuestGenerationErrorCodes.Unsafe), EvalData.Fail(QuestGenerationErrorCodes.ProviderFailed)]);

        Assert.Equal(8, summary.Passed);
        Assert.Equal(0.8, summary.PassRate, 3);
        Assert.Equal("PASS", summary.Verdict);
    }

    [Fact]
    public async Task Build_RunStoppedByTheCostCap_IsIncompleteWithThePartialPassRate()
    {
        var logger = new CollectingAiCallLogger();
        var requests = Enumerable.Range(1, 5).Select(i => EvalData.Request($"r{i}")).ToList();
        var run = await new EvalRunner(new ScriptedPipeline(logger, Passes(5)), logger)
            .RunAsync(requests, 0.003m, null, CancellationToken.None);

        var summary = SummaryBuilder.Build(new RunInfo("m", _now, 5), run);

        Assert.Equal(Verdicts.Incomplete, summary.Verdict);
        Assert.Equal(1.0, summary.PassRate, 3);
        Assert.NotEmpty(summary.SkippedRequestIds);
    }

    [Fact]
    public async Task Build_FewerRequestsThanTheSet_LabelsTheHeadlineAsASubset()
    {
        var logger = new CollectingAiCallLogger();
        var run = await new EvalRunner(new ScriptedPipeline(logger, Passes(1)), logger)
            .RunAsync([EvalData.Request("r1")], 1m, null, CancellationToken.None);

        var summary = SummaryBuilder.Build(new RunInfo("m", _now, 1, 20), run);

        Assert.True(summary.IsSubset);
        Assert.Equal("PASS (subset: 1 of 20, not M0 evidence)", summary.Headline);
        Assert.Equal(Verdicts.Pass, summary.Verdict);
    }

    [Fact]
    public async Task Build_SevenOfTenPass_IsFail()
    {
        var summary = await BuildAsync(10, [.. Passes(7), .. Enumerable.Repeat(EvalData.Fail(QuestGenerationErrorCodes.Unsafe), 3)]);

        Assert.Equal("FAIL", summary.Verdict);
    }

    [Fact]
    public async Task Build_NothingRan_IsFailNotPass()
    {
        var summary = await BuildAsync(5);

        Assert.Equal(0, summary.RequestsRun);
        Assert.Equal("FAIL", summary.Verdict);
    }

    [Fact]
    public async Task Build_RetryNeeded_FirstAttemptRateIsLowerThanPassRate()
    {
        var summary = await BuildAsync(3, EvalData.Pass(), EvalData.PassAfterRetry("time.sessionsExceeded"), EvalData.Pass());

        Assert.Equal(3, summary.Passed);
        Assert.Equal(2, summary.PassedFirstAttempt);
        Assert.Equal(2d / 3, summary.FirstAttemptPassRate, 3);
    }

    [Fact]
    public async Task Build_RejectionsOnSeveralAttempts_CountsEachCodePerAttempt()
    {
        var generation = EvalData.Call(outcome: AiCallOutcomes.Rejected, codes: ["time.sessionsExceeded", "materials.notAllowed"]);
        var secondTry = EvalData.Call(outcome: AiCallOutcomes.Rejected, codes: ["time.sessionsExceeded"]);
        var summary = await BuildAsync(
            2,
            EvalData.PassAfterRetry("time.sessionsExceeded"),
            EvalData.Fail(QuestGenerationErrorCodes.InvalidAfterRetries, calls: [generation, secondTry, EvalData.Call(outcome: AiCallOutcomes.Rejected, codes: ["cost.overLimit"])]));

        Assert.Equal(2, summary.RejectionCodesByAttempt["1"]["time.sessionsExceeded"]);
        Assert.Equal(1, summary.RejectionCodesByAttempt["1"]["materials.notAllowed"]);
        Assert.Equal(1, summary.RejectionCodesByAttempt["2"]["time.sessionsExceeded"]);
        Assert.Equal(1, summary.RejectionCodesByAttempt["3"]["cost.overLimit"]);
        Assert.Equal(1, summary.FailureCodes[QuestGenerationErrorCodes.InvalidAfterRetries]);
    }

    [Fact]
    public async Task Build_FidelityAndSafety_AreListedPerRequest()
    {
        var summary = await BuildAsync(
            2,
            EvalData.PassAfterRetry("request.sessionsChanged", "time.sessionsExceeded"),
            EvalData.Fail(QuestGenerationErrorCodes.Unsafe, reasons: ["Uses a hot stove."]));

        var fidelity = Assert.Single(summary.FidelityFailures);
        Assert.Equal(("r1", 1), (fidelity.RequestId, fidelity.Attempt));
        Assert.Equal(["request.sessionsChanged"], fidelity.Codes);
        var flag = Assert.Single(summary.SafetyFlags);
        Assert.Equal("r2", flag.RequestId);
        Assert.Equal(["Uses a hot stove."], flag.Concerns);
    }

    [Fact]
    public async Task Build_CostAndLatency_AreTotalledAndSummarisedPerRequest()
    {
        var summary = await BuildAsync(3, EvalData.Pass(0.002m, 10), EvalData.Pass(0.004m, 30), EvalData.Fail(QuestGenerationErrorCodes.Unsafe, cost: 0.006m));

        Assert.Equal(0.012m, summary.Cost.TotalUsd);
        Assert.Equal(0.006m, summary.Cost.CostPerQuestUsd);
        Assert.Equal(0.004m, summary.Cost.CostPerRequestUsd);
        Assert.Equal(10, summary.Latency.MedianSecondsPerRequest);
        Assert.Equal(30, summary.Latency.MaxSecondsPerRequest);
    }

    [Fact]
    public async Task Build_NoQuestReturned_CostPerQuestIsNull()
    {
        var summary = await BuildAsync(1, EvalData.Fail(QuestGenerationErrorCodes.ProviderFailed));

        Assert.Null(summary.Cost.CostPerQuestUsd);
    }

    [Fact]
    public async Task Build_AQuest_ShowsMissionsAndSessionsNeededAgainstSessionsAsked()
    {
        var summary = await BuildAsync(2, EvalData.Pass(), EvalData.Fail(QuestGenerationErrorCodes.Unsafe));

        var quest = QuestFixtures.JuiceLab();
        var row = summary.Requests[0];
        Assert.Equal(quest.Missions.Count, row.Missions);
        Assert.Equal(6, row.SessionsRequested);
        Assert.InRange(row.SessionsNeeded!.Value, 1, quest.Sessions);
        Assert.Equal("quest", row.Result);
        Assert.Null(summary.Requests[1].SessionsNeeded);
        Assert.Equal(QuestGenerationErrorCodes.Unsafe, summary.Requests[1].Result);
    }

    [Fact]
    public async Task Build_AnyRun_NamesTheModelPromptVersionsAndDate()
    {
        var summary = await BuildAsync(1, EvalData.Pass());

        Assert.Equal("test-model", summary.Model);
        Assert.Equal("v1", summary.PromptVersions[AiPurposes.QuestGeneration]);
        Assert.Equal("v1", summary.PromptVersions[AiPurposes.SafetyReview]);
        Assert.Equal(_now, summary.GeneratedAtUtc);
    }
}
