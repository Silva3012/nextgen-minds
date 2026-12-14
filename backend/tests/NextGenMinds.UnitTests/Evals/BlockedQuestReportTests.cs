using Microsoft.Extensions.Logging.Abstractions;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Evals;
using NextGenMinds.UnitTests.Quests;
using NextGenMinds.UnitTests.Quests.Generation;

namespace NextGenMinds.UnitTests.Evals;

/// <summary>An unsafe request keeps the Quest the review blocked in its report file, so the objection can be checked.</summary>
public sealed class BlockedQuestReportTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blocked-" + Guid.NewGuid().ToString("N"));
    private readonly CollectingAiCallLogger _logger = new();

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private async Task<string> RunAsync(FakeSafetyReviewer reviewer, FakeQuestGenerator generator)
    {
        var capture = new CapturingSafetyReviewer(reviewer, QuestFixtures.Validator());
        var pipeline = new QuestGenerationPipeline(
            generator,
            capture,
            QuestFixtures.Validator(),
            new RequestFidelityCheck(),
            _logger,
            QuestFixtures.Data,
            QuestFixtures.DefaultOptions,
            NullLogger<QuestGenerationPipeline>.Instance);
        var run = await new EvalRunner(pipeline, _logger, capture).RunAsync([EvalData.Request("r1")], 1m, null, CancellationToken.None);
        var summary = SummaryBuilder.Build(new RunInfo("m", new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero), 1), run);
        var folder = await ReportWriter.WriteAsync(_root, summary, run.Outcomes, CancellationToken.None);
        return await File.ReadAllTextAsync(Path.Combine(folder, "quests", "r1.md"));
    }

    [Fact]
    public async Task WriteAsync_UnsafeOutcome_KeepsTheBlockedQuestBelowTheReasons()
    {
        var reviewer = FakeSafetyReviewer.With(new SafetyVerdict(false, ["Mission 5 uses scissors."]));

        var markdown = await RunAsync(reviewer, new FakeQuestGenerator(FakeQuestGenerator.Draft(QuestFixtures.Json("juice-lab-v2.json"))));

        Assert.Contains("- Mission 5 uses scissors.", markdown, StringComparison.Ordinal);
        var blocked = markdown.IndexOf("## The Quest the safety review blocked", StringComparison.Ordinal);
        Assert.True(blocked > markdown.IndexOf("- Mission 5 uses scissors.", StringComparison.Ordinal));
        Assert.Contains("### Juice Lab", markdown[blocked..], StringComparison.Ordinal);
        Assert.DoesNotContain("Rate this Quest", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WriteAsync_PassedOutcome_HasNoBlockedQuestSection()
    {
        var markdown = await RunAsync(FakeSafetyReviewer.Safe(), new FakeQuestGenerator(FakeQuestGenerator.Draft(QuestFixtures.Json("juice-lab-v2.json"))));

        Assert.DoesNotContain("safety review blocked", markdown, StringComparison.Ordinal);
        Assert.Contains("# Juice Lab", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WriteAsync_ReviewNeverReached_HasNoBlockedQuestSection()
    {
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Failed(), FakeQuestGenerator.Failed(), FakeQuestGenerator.Failed());

        var markdown = await RunAsync(FakeSafetyReviewer.Safe(), generator);

        Assert.Contains("No Quest was made", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("safety review blocked", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void RenderFailure_BlockedJsonThatIsNotAQuest_ShowsTheRawJsonInACodeBlock()
    {
        var failure = new QuestGenerationFailure("generation.unsafe", "Not safe.", ["Hot stove."]);

        var markdown = QuestMarkdown.RenderFailure(EvalData.Request("x"), failure, new BlockedDraft("{\"odd\":true}", null));

        Assert.Contains("```json\n{\"odd\":true}\n```", markdown.ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }
}
