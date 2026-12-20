using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Evals;
using NextGenMinds.UnitTests.Quests;
using NextGenMinds.UnitTests.Quests.Generation;

namespace NextGenMinds.UnitTests.Evals;

/// <summary>
/// QA: the real pipeline, validator, fidelity check, runner, command and report writer, with only the generator and
/// safety reviewer faked. Proves the numbers in the report and the exit code, offline and free.
/// </summary>
public sealed class EvalEndToEndQaTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "evals-qa-" + Guid.NewGuid().ToString("N"));
    private readonly CollectingAiCallLogger _logger = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public EvalEndToEndQaTests() => Directory.CreateDirectory(_root);

    private string ReportsRoot => Path.Combine(_root, "reports");

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private static string Good() => QuestFixtures.Json("juice-lab-v2.json");

    private static string With(string property, JsonNode value)
    {
        var quest = JsonNode.Parse(Good())!.AsObject();
        quest[property] = value;
        return quest.ToJsonString();
    }

    private static string WrongMinutes() => With("minutesPerSession", 50);

    private static string WrongInterests(params string[] interests) =>
        With("interests", new JsonArray([.. interests.Select(i => (JsonNode)JsonValue.Create(i))]));

    private static Result<AiOutput<string>, AiFailure> Draft(string json) => FakeQuestGenerator.Draft(json);

    private string RequestsFile(int count)
    {
        var items = Enumerable.Range(1, count)
            .Select(i => $$"""{ "id": "r{{i}}", "why": "w", "interests": ["music", "food"], "sessions": 6, "minutesPerSession": 45 }""");
        var path = Path.Combine(_root, "requests.json");
        File.WriteAllText(path, "[" + string.Join(",", items) + "]");
        return path;
    }

    private QuestGenerationPipeline Pipeline(IQuestGenerator generator, ISafetyReviewer reviewer) => new(
        generator,
        reviewer,
        QuestFixtures.Validator(),
        new RequestFidelityCheck(),
        _logger,
        QuestFixtures.Data,
        QuestFixtures.DefaultOptions,
        Microsoft.Extensions.Logging.Abstractions.NullLogger<QuestGenerationPipeline>.Instance);

    private GenerationCommand Command(QuestGenerationPipeline pipeline, string requestsPath, bool hasKey = true) => new(
        new EvalRunner(pipeline, _logger),
        new EvalSettings("claude-haiku-5-5", hasKey, 0.005m, requestsPath, ReportsRoot),
        TimeProvider.System,
        _output,
        _error);

    private static EvalOptions Options(decimal maxCost = 0.50m) => new(null, [], null, maxCost, null, null);

    /// <summary>Ten requests: the first <paramref name="good"/> pass first time, the rest never fit the minutes asked.</summary>
    private static FakeQuestGenerator TenRequests(int good)
    {
        var replies = new List<Result<AiOutput<string>, AiFailure>>();
        for (var i = 0; i < 10; i++)
        {
            if (i < good)
            {
                replies.Add(Draft(Good()));
            }
            else
            {
                replies.AddRange([Draft(WrongMinutes()), Draft(WrongMinutes()), Draft(WrongMinutes())]);
            }
        }

        return new FakeQuestGenerator([.. replies]);
    }

    private static JsonElement ReadSummary(string folder) =>
        JsonElement.Parse(File.ReadAllText(Path.Combine(folder, "summary.json")));

    [Theory]
    [InlineData(8, "PASS", 0)]
    [InlineData(7, "FAIL", 1)]
    public async Task Run_TenRequests_VerdictAndExitCodeFollowThe80PercentBar(int good, string verdict, int exitCode)
    {
        var generator = TenRequests(good);
        var path = RequestsFile(10);

        var code = await Command(Pipeline(generator, FakeSafetyReviewer.Safe()), path).ExecuteAsync(Options(), CancellationToken.None);

        Assert.Equal(exitCode, code);
        var folder = Assert.Single(Directory.GetDirectories(ReportsRoot));
        Assert.Matches(@"^\d{8}-\d{6}-claude-haiku-5-5$", Path.GetFileName(folder));
        var json = ReadSummary(folder);
        Assert.Equal(verdict, json.GetProperty("verdict").GetString());
        Assert.Equal(good, json.GetProperty("passed").GetInt32());
        Assert.Equal(good / 10.0, json.GetProperty("passRate").GetDouble(), 6);
        Assert.Equal(good / 10.0, json.GetProperty("firstAttemptPassRate").GetDouble(), 6);
        Assert.Equal(10, json.GetProperty("requestsRun").GetInt32());
        Assert.Equal(10, Directory.GetFiles(Path.Combine(folder, "quests"), "*.md").Length);
        Assert.True(File.Exists(Path.Combine(folder, "summary.md")));
        Assert.Contains(verdict, await File.ReadAllTextAsync(Path.Combine(folder, "summary.md")), StringComparison.Ordinal);

        // Every failed request: 3 attempts, minutesChanged on each attempt, ended as invalidAfterRetries.
        var failed = 10 - good;
        var failures = json.GetProperty("failureCodes");
        Assert.Equal(failed, failures.GetProperty(QuestGenerationErrorCodes.InvalidAfterRetries).GetInt32());
        var byAttempt = json.GetProperty("rejectionCodesByAttempt");
        foreach (var attempt in new[] { "1", "2", "3" })
        {
            Assert.Equal(failed, byAttempt.GetProperty(attempt).GetProperty(RequestFidelityCheck.MinutesChanged).GetInt32());
        }

        Assert.Equal(failed * 3, json.GetProperty("fidelityFailures").GetArrayLength());
        Assert.Equal(3, generator.Requests.Skip(good).Take(3).Count());
    }

    [Fact]
    public async Task Run_RetryNeededOnce_PassRateAndFirstAttemptRateDiffer()
    {
        // r1 passes first time; r2 fails fidelity once then passes; r3 passes first time.
        var generator = new FakeQuestGenerator(Draft(Good()), Draft(WrongMinutes()), Draft(Good()), Draft(Good()));

        await Command(Pipeline(generator, FakeSafetyReviewer.Safe()), RequestsFile(3)).ExecuteAsync(Options(), CancellationToken.None);

        var json = ReadSummary(Assert.Single(Directory.GetDirectories(ReportsRoot)));
        Assert.Equal(1.0, json.GetProperty("passRate").GetDouble(), 6);
        Assert.Equal(2 / 3.0, json.GetProperty("firstAttemptPassRate").GetDouble(), 6);
        Assert.Equal(1, json.GetProperty("rejectionCodesByAttempt").GetProperty("1").GetProperty("request.minutesChanged").GetInt32());
        Assert.False(json.GetProperty("rejectionCodesByAttempt").TryGetProperty("2", out _));
    }

    [Fact]
    public async Task Run_UnsafeVerdict_IsCountedAsASafetyFlagAndNotAPass()
    {
        var reviewer = FakeSafetyReviewer.With(new SafetyVerdict(false, ["Uses a hot stove"]));

        var code = await Command(Pipeline(new FakeQuestGenerator(Draft(Good())), reviewer), RequestsFile(1))
            .ExecuteAsync(Options(), CancellationToken.None);

        Assert.Equal(1, code);
        var json = ReadSummary(Assert.Single(Directory.GetDirectories(ReportsRoot)));
        Assert.Equal(0, json.GetProperty("passed").GetInt32());
        var flag = Assert.Single(json.GetProperty("safetyFlags").EnumerateArray());
        Assert.Equal("r1", flag.GetProperty("requestId").GetString());
        Assert.Equal(1, json.GetProperty("failureCodes").GetProperty(QuestGenerationErrorCodes.Unsafe).GetInt32());
    }

    [Fact]
    public async Task Run_CostCapReached_StopsBeforeTheNextRequestAndListsTheOnesNotRun()
    {
        // Each fake call costs 0.001; a passing request is generator + review = 0.002. Estimate 0.005, cap 0.007: r1 (0.002) and r2 (0.004) start, then 0.004 + 0.005 is over the cap, so stop.
        var generator = new FakeQuestGenerator(Draft(Good()), Draft(Good()), Draft(Good()), Draft(Good()), Draft(Good()));

        await Command(Pipeline(generator, FakeSafetyReviewer.Safe()), RequestsFile(5)).ExecuteAsync(Options(maxCost: 0.007m), CancellationToken.None);

        var folder = Assert.Single(Directory.GetDirectories(ReportsRoot));
        var json = ReadSummary(folder);
        Assert.Equal(2, json.GetProperty("requestsRun").GetInt32());
        Assert.Equal(["r3", "r4", "r5"], json.GetProperty("skippedRequestIds").EnumerateArray().Select(e => e.GetString()!).ToArray());
        Assert.Equal(2, generator.Requests.Count);
        Assert.Contains("Not run: r3, r4, r5", await File.ReadAllTextAsync(Path.Combine(folder, "summary.md")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_NoApiKey_ExitsTwoMakesNoCallsAndWritesNothing()
    {
        var generator = new FakeQuestGenerator();

        var code = await Command(Pipeline(generator, FakeSafetyReviewer.Safe()), RequestsFile(3), hasKey: false)
            .ExecuteAsync(Options(), CancellationToken.None);

        Assert.Equal(2, code);
        Assert.Empty(generator.Requests);
        Assert.False(Directory.Exists(ReportsRoot));
    }

    [Fact]
    public async Task Run_CancelledMidRun_WritesAPartialReportAndListsTheRequestsNotRun()
    {
        using var cancel = new CancellationTokenSource();
        var generator = new CancellingGenerator(cancel, cancelOnCall: 2, Good());
        var pipeline = Pipeline(generator, FakeSafetyReviewer.Safe());

        var code = await Command(pipeline, RequestsFile(5)).ExecuteAsync(Options(), cancel.Token);

        var folder = Assert.Single(Directory.GetDirectories(ReportsRoot));
        var json = ReadSummary(folder);
        Assert.Equal(1, json.GetProperty("requestsRun").GetInt32());
        Assert.Equal(5, json.GetProperty("requestsPlanned").GetInt32());
        Assert.Equal(["r2", "r3", "r4", "r5"], json.GetProperty("skippedRequestIds").EnumerateArray().Select(e => e.GetString()!).ToArray());
        Assert.Contains("cancelled", json.GetProperty("stoppedBecause").GetString(), StringComparison.Ordinal);
        Assert.Single(Directory.GetFiles(Path.Combine(folder, "quests"), "*.md")); // the one Quest that ran, plus its seed file
        Assert.Single(Directory.GetFiles(Path.Combine(folder, "quests"), "*.json"));
        Assert.Equal(3, code); // INCOMPLETE: a stopped run never claims the bar was met
        Assert.Equal("INCOMPLETE", json.GetProperty("verdict").GetString());
        Assert.Contains("were not run", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pipeline_InterestsDifferingOnlyByCaseAndWhitespace_PassFirstTime()
    {
        var generator = new FakeQuestGenerator(Draft(WrongInterests("  MUSIC", "Food ")));

        var result = await Pipeline(generator, FakeSafetyReviewer.Safe()).GenerateAsync(new QuestRequest(["music", "food"], 6, 45), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(generator.Requests);
    }

    [Theory]
    [InlineData("music", "food", "robots")]
    [InlineData("music")]
    public async Task Pipeline_ExtraOrMissingInterest_IsRetriedThenFailsAfterThreeAttempts(params string[] quest)
    {
        var generator = new FakeQuestGenerator(
            Draft(WrongInterests(quest)), Draft(WrongInterests(quest)), Draft(WrongInterests(quest)));
        var calls = new RecordingCallLogger();
        var pipeline = new QuestGenerationPipeline(
            generator, FakeSafetyReviewer.Safe(), QuestFixtures.Validator(), new RequestFidelityCheck(), calls,
            QuestFixtures.Data, QuestFixtures.DefaultOptions,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<QuestGenerationPipeline>.Instance);

        var result = await pipeline.GenerateAsync(new QuestRequest(["music", "food"], 6, 45), CancellationToken.None);

        Assert.Equal(QuestGenerationErrorCodes.InvalidAfterRetries, result.Error.Code);
        Assert.Equal(3, generator.Requests.Count);
        Assert.StartsWith("[request.interestsChanged] interests:", Assert.Single(generator.Requests[2].Rejected!.Problems), StringComparison.Ordinal);
        Assert.All(calls.Calls, call => Assert.Equal([RequestFidelityCheck.InterestsChanged], call.RejectionCodes));
    }

    [Fact]
    public async Task Pipeline_SessionsAndMinutesBothWrong_FeedsBothCodesBackAndCountsThem()
    {
        var wrong = JsonNode.Parse(With("sessions", 7))!.AsObject();
        wrong["minutesPerSession"] = 50;
        var generator = new FakeQuestGenerator(Draft(wrong.ToJsonString()), Draft(Good()));
        var calls = new RecordingCallLogger();
        var pipeline = new QuestGenerationPipeline(
            generator, FakeSafetyReviewer.Safe(), QuestFixtures.Validator(), new RequestFidelityCheck(), calls,
            QuestFixtures.Data, QuestFixtures.DefaultOptions,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<QuestGenerationPipeline>.Instance);

        var result = await pipeline.GenerateAsync(new QuestRequest(["music", "food"], 6, 45), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var problems = generator.Requests[1].Rejected!.Problems;
        Assert.Contains(problems, p => p.StartsWith("[request.sessionsChanged]", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("[request.minutesChanged]", StringComparison.Ordinal));
        Assert.Equal([RequestFidelityCheck.SessionsChanged, RequestFidelityCheck.MinutesChanged], calls.Calls[0].RejectionCodes);
    }

    [Fact]
    public async Task LoggerAiCallLogger_RejectedCall_LogsCodesOnlyNoQuestTextOrPrompt()
    {
        var sink = new CapturingLogger<LoggerAiCallLogger>();
        var call = new AiCallRecord(AiPurposes.QuestGeneration, "v1", "m", 1, 2, 0.001m, TimeSpan.FromMilliseconds(5), AiCallOutcomes.Rejected)
        {
            RejectionCodes = ["request.minutesChanged"],
        };

        await new LoggerAiCallLogger(sink).LogAsync(call, CancellationToken.None);

        var line = Assert.Single(sink.Lines);
        Assert.Contains("request.minutesChanged", line, StringComparison.Ordinal);
        Assert.DoesNotContain("Juice", line, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Run_Output_NeverContainsAKeyOrPromptText()
    {
        await Command(Pipeline(new FakeQuestGenerator(Draft(Good())), FakeSafetyReviewer.Safe()), RequestsFile(1), hasKey: true)
            .ExecuteAsync(Options(), CancellationToken.None);

        var console = _output + _error.ToString();
        Assert.DoesNotContain("sk-ant", console, StringComparison.Ordinal);
        Assert.DoesNotContain("ApiKey\"", console.Replace(GenerationCommand.SetKeyCommand, string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    private sealed class CancellingGenerator(CancellationTokenSource cancel, int cancelOnCall, string json) : IQuestGenerator
    {
        private int _calls;

        public Task<Result<AiOutput<string>, AiFailure>> GenerateAsync(QuestDraftRequest request, CancellationToken cancellationToken)
        {
            if (++_calls == cancelOnCall)
            {
                cancel.Cancel();
                cancellationToken.ThrowIfCancellationRequested();
            }

            return Task.FromResult(Draft(json));
        }
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add(formatter(state, exception));
    }
}
