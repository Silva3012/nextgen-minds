using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Evals;

namespace NextGenMinds.UnitTests.Evals;

public sealed class GenerationCommandTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "evals-" + Guid.NewGuid().ToString("N"));
    private readonly CollectingAiCallLogger _logger = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public GenerationCommandTests()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(
            RequestsPath,
            """
            [
              { "id": "a", "why": "first", "interests": ["music"], "sessions": 4, "minutesPerSession": 30 },
              { "id": "b", "why": "second", "interests": ["food"], "sessions": 5, "minutesPerSession": 40 },
              { "id": "c", "why": "third", "interests": ["dogs"], "sessions": 3, "minutesPerSession": 20 }
            ]
            """);
    }

    private string RequestsPath => Path.Combine(_root, "requests.json");

    private string ReportsRoot => Path.Combine(_root, "reports");

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private GenerationCommand Command(ScriptedPipeline pipeline, bool hasKey = true) => new(
        new EvalRunner(pipeline, _logger),
        new EvalSettings("claude-haiku-5-5", hasKey, 0.005m, RequestsPath, ReportsRoot),
        new FixedTime(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)),
        _output,
        _error);

    private static EvalOptions Options(decimal maxCost = 0.50m, int? limit = null, params string[] only) =>
        new(null, only, limit, maxCost, null, null);

    [Fact]
    public async Task ExecuteAsync_NoApiKey_PrintsTheSecretsCommandMakesNoCallsAndExitsNonZero()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass());

        var code = await Command(pipeline, hasKey: false).ExecuteAsync(Options(), CancellationToken.None);

        Assert.Equal(2, code);
        Assert.Empty(pipeline.Requests);
        Assert.Contains("dotnet user-secrets set \"Ai:Anthropic:ApiKey\"", _error.ToString(), StringComparison.Ordinal);
        Assert.Contains("--project backend/evals/NextGenMinds.Evals", _error.ToString(), StringComparison.Ordinal);
        Assert.False(Directory.Exists(ReportsRoot));
    }

    [Fact]
    public async Task ExecuteAsync_AllPass_PrintsTheEstimateBeforeRunningWritesTheReportAndExitsZero()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(), EvalData.Pass(), EvalData.Pass());

        var code = await Command(pipeline).ExecuteAsync(Options(), CancellationToken.None);

        Assert.Equal(0, code);
        var text = _output.ToString();
        Assert.Contains("3 request(s) with claude-haiku-5-5. Estimated cost about US$0.015", text, StringComparison.Ordinal);
        Assert.Contains("cap US$0.50", text, StringComparison.Ordinal);
        Assert.True(text.IndexOf("Estimated cost", StringComparison.Ordinal) < text.IndexOf("a: quest", StringComparison.Ordinal));
        Assert.Contains("PASS", text, StringComparison.Ordinal);
        var folder = Assert.Single(Directory.GetDirectories(ReportsRoot));
        Assert.EndsWith("20261210-090000-claude-haiku-5-5", folder, StringComparison.Ordinal);
        Assert.Equal(["a.json", "a.md", "b.json", "b.md", "c.json", "c.md"], Directory.GetFiles(Path.Combine(folder, "quests")).Select(Path.GetFileName).Order().ToList());
    }

    [Fact]
    public async Task ExecuteAsync_BelowTheBar_ExitsOne()
    {
        var pipeline = new ScriptedPipeline(
            _logger,
            EvalData.Pass(),
            EvalData.Fail(QuestGenerationErrorCodes.Unsafe),
            EvalData.Fail(QuestGenerationErrorCodes.Unsafe));

        var code = await Command(pipeline).ExecuteAsync(Options(), CancellationToken.None);

        Assert.Equal(1, code);
        Assert.Contains("FAIL", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_CostCapReached_StopsEarlyStillWritesTheReportAndSaysWhy()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(0.03m), EvalData.Pass(0.03m), EvalData.Pass(0.03m));

        var code = await Command(pipeline).ExecuteAsync(Options(maxCost: 0.05m), CancellationToken.None);

        Assert.Equal(3, code);
        Assert.Contains("INCOMPLETE", _output.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("PASS", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal(2, pipeline.Requests.Count);
        Assert.Contains("stopped early because the cost cap was reached; 1 request(s) were not run", _output.ToString(), StringComparison.Ordinal);
        var folder = Assert.Single(Directory.GetDirectories(ReportsRoot));
        Assert.Contains("Not run: c", await File.ReadAllTextAsync(Path.Combine(folder, "summary.md")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_NextRequestWouldPassTheCap_StopsBeforeItAndExitsThree()
    {
        // Spent 0.03 after r1; estimate 0.005 each; cap 0.034: 0.03 + 0.005 > 0.034, so r2 never starts.
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(0.03m), EvalData.Pass(0.03m));

        var code = await Command(pipeline).ExecuteAsync(Options(maxCost: 0.034m), CancellationToken.None);

        Assert.Equal(3, code);
        Assert.Single(pipeline.Requests);
    }

    [Fact]
    public async Task ExecuteAsync_CancelledMidRun_IsIncompleteAndExitsThree()
    {
        using var cancel = new CancellationTokenSource();
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass(), EvalData.Pass(), EvalData.Pass());
        pipeline.AfterRequest = () => cancel.Cancel();

        var code = await Command(pipeline).ExecuteAsync(Options(), cancel.Token);

        Assert.Equal(3, code);
        Assert.Single(pipeline.Requests);
        Assert.Contains("INCOMPLETE", _output.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("PASS", _output.ToString(), StringComparison.Ordinal);
        var folder = Assert.Single(Directory.GetDirectories(ReportsRoot));
        Assert.Contains("## Result: INCOMPLETE", await File.ReadAllTextAsync(Path.Combine(folder, "summary.md")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_SubsetRun_SaysSoInTheHeadlineAndKeepsTheExitCode()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass());

        var code = await Command(pipeline).ExecuteAsync(Options(limit: 1), CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Contains("PASS (subset: 1 of 3, not M0 evidence)", _output.ToString(), StringComparison.Ordinal);
        var folder = Assert.Single(Directory.GetDirectories(ReportsRoot));
        var markdown = await File.ReadAllTextAsync(Path.Combine(folder, "summary.md"));
        Assert.Contains("Subset: 1 of 3 requests", markdown, StringComparison.Ordinal);
        Assert.Contains("## Result: PASS (subset: 1 of 3, not M0 evidence)", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_EstimateAboveTheCap_WarnsBeforeTheFirstCall()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass());

        await Command(pipeline).ExecuteAsync(Options(maxCost: 0.01m, limit: 1), CancellationToken.None);

        Assert.DoesNotContain("above the cap", _output.ToString(), StringComparison.Ordinal);

        var second = new ScriptedPipeline(_logger, EvalData.Pass(), EvalData.Pass(), EvalData.Pass());
        await Command(second).ExecuteAsync(Options(maxCost: 0.01m), CancellationToken.None);

        Assert.Contains("above the cap", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_LimitAndOnly_RunTheChosenSubset()
    {
        var limited = new ScriptedPipeline(_logger, EvalData.Pass());
        await Command(limited).ExecuteAsync(Options(limit: 1), CancellationToken.None);
        var picked = new ScriptedPipeline(_logger, EvalData.Pass(), EvalData.Pass());
        await Command(picked).ExecuteAsync(Options(only: ["c", "a"]), CancellationToken.None);

        Assert.Equal([["music"]], limited.Requests.Select(request => request.Interests).ToList());
        Assert.Equal(["music", "dogs"], picked.Requests.Select(request => request.Interests[0]).ToList());
    }

    [Fact]
    public async Task ExecuteAsync_UnknownId_ExitsTwoWithoutCalls()
    {
        var pipeline = new ScriptedPipeline(_logger, EvalData.Pass());

        var code = await Command(pipeline).ExecuteAsync(Options(only: ["nope"]), CancellationToken.None);

        Assert.Equal(2, code);
        Assert.Contains("nope", _error.ToString(), StringComparison.Ordinal);
        Assert.Empty(pipeline.Requests);
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
