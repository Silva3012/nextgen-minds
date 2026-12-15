using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Evals;

using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Evals;

public sealed class EvalRunnerTests
{
    private readonly CollectingAiCallLogger _logger = new();

    private static List<EvalRequest> Requests(int count) =>
        Enumerable.Range(1, count).Select(i => EvalData.Request($"r{i}")).ToList();

    [Fact]
    public async Task RunAsync_MixedResults_CountsPassesAndFailuresAndKeepsTheCallsPerRequest()
    {
        var pipeline = new ScriptedPipeline(
            _logger,
            EvalData.Pass(),
            EvalData.Fail(QuestGenerationErrorCodes.InvalidAfterRetries),
            EvalData.PassAfterRetry("time.sessionsExceeded"));

        var run = await new EvalRunner(pipeline, _logger).RunAsync(Requests(3), 1m, null, CancellationToken.None);

        Assert.Equal(StopReason.None, run.Stopped);
        Assert.Equal([true, false, true], run.Outcomes.Select(outcome => outcome.Passed).ToList());
        Assert.Equal([true, false, false], run.Outcomes.Select(outcome => outcome.PassedFirstAttempt).ToList());
        Assert.Equal([2, 1, 3], run.Outcomes.Select(outcome => outcome.Calls.Count).ToList());
        Assert.Equal(QuestGenerationErrorCodes.InvalidAfterRetries, run.Outcomes[1].Failure!.Code);
        Assert.Equal(["r1", "r2", "r3"], run.Outcomes.Select(o => o.Request.Id).ToList());
    }

    [Fact]
    public async Task RunAsync_AnyRequest_SendsTheRequestAsAskedAndRunsInOrder()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(), EvalData.Pass());
        var requests = new[] { EvalData.Request("a", 3, 20), EvalData.Request("b", 8, 60) };

        await new EvalRunner(pipeline, _logger).RunAsync(requests, 1m, null, CancellationToken.None);

        Assert.Equal([(3, 20), (8, 60)], pipeline.Requests.Select(request => (request.Sessions, request.MinutesPerSession)).ToList());
        Assert.Equal(["music", "food"], pipeline.Requests[0].Interests);
    }

    [Fact]
    public async Task RunAsync_SpendReachesTheCap_StopsBeforeTheNextRequest()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(0.04m), EvalData.Pass(0.04m), EvalData.Pass(0.04m), EvalData.Pass(0.04m));

        var run = await new EvalRunner(pipeline, _logger).RunAsync(Requests(4), 0.08m, null, CancellationToken.None);

        Assert.Equal(StopReason.CostCap, run.Stopped);
        Assert.Equal(2, run.Outcomes.Count);
        Assert.Equal(["r3", "r4"], run.SkippedIds);
        Assert.Equal(2, pipeline.Requests.Count);
        Assert.Equal(0.08m, run.SpentUsd);
    }

    [Fact]
    public async Task RunAsync_SpendStaysBelowTheCap_RunsEverything()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(0.04m), EvalData.Pass(0.04m));

        var run = await new EvalRunner(pipeline, _logger).RunAsync(Requests(2), 0.081m, null, CancellationToken.None);

        Assert.Equal(StopReason.None, run.Stopped);
        Assert.Empty(run.SkippedIds);
    }

    [Fact]
    public async Task RunAsync_CancelledBeforeStart_RunsNothingAndSaysSo()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass());
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var run = await new EvalRunner(pipeline, _logger).RunAsync(Requests(1), 1m, null, cancelled.Token);

        Assert.Equal(StopReason.Cancelled, run.Stopped);
        Assert.Empty(run.Outcomes);
        Assert.Equal(["r1"], run.SkippedIds);
    }

    [Fact]
    public async Task RunAsync_EachRequestFinishes_ReportsProgress()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(), EvalData.Pass());
        var seen = new List<string>();

        await new EvalRunner(pipeline, _logger).RunAsync(Requests(2), 1m, outcome => seen.Add(outcome.Request.Id), CancellationToken.None);

        Assert.Equal(["r1", "r2"], seen);
    }

    [Fact]
    public async Task RunAsync_RealPipelineWithFakeGenerator_RecordsRejectionCodesPerAttempt()
    {
        // The real pipeline and validator: attempt 1 asks for the wrong minutes, attempt 2 is right.
        var wrongMinutes = System.Text.Json.Nodes.JsonNode.Parse(QuestFixtures.Json("juice-lab-v2.json"))!.AsObject();
        wrongMinutes["minutesPerSession"] = 50;
        var generator = new UnitTests.Quests.Generation.FakeQuestGenerator(
            UnitTests.Quests.Generation.FakeQuestGenerator.Draft(wrongMinutes.ToJsonString()),
            UnitTests.Quests.Generation.FakeQuestGenerator.Draft(QuestFixtures.Json("juice-lab-v2.json")));
        var pipeline = new QuestGenerationPipeline(
            generator,
            UnitTests.Quests.Generation.FakeSafetyReviewer.Safe(),
            QuestFixtures.Validator(),
            new RequestFidelityCheck(),
            _logger,
            QuestFixtures.Data,
            QuestFixtures.DefaultOptions,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<QuestGenerationPipeline>.Instance);

        var run = await new EvalRunner(pipeline, _logger).RunAsync([EvalData.Request()], 1m, null, CancellationToken.None);

        var outcome = Assert.Single(run.Outcomes);
        Assert.True(outcome.Passed);
        Assert.False(outcome.PassedFirstAttempt);
        Assert.Equal(["request.minutesChanged"], outcome.Attempts[0].RejectionCodes);
        Assert.Empty(outcome.Attempts[1].RejectionCodes);
    }
}
