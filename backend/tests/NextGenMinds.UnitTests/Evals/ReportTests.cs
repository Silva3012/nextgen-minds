using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Evals;

using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Evals;

public sealed class ReportTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "evals-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void RenderQuest_AQuest_ShowsTheRequestOnTopThenTheWholeQuest()
    {
        var quest = QuestFixtures.JuiceLab();

        var markdown = QuestMarkdown.Render(EvalData.Request("juice"), quest);

        Assert.StartsWith("> **Request `juice`**", markdown, StringComparison.Ordinal);
        Assert.Contains("Why it is in the set: a reason", markdown, StringComparison.Ordinal);
        Assert.Contains($"# {quest.Title}", markdown, StringComparison.Ordinal);
        Assert.Contains(quest.DrivingQuestion, markdown, StringComparison.Ordinal);
        Assert.All(quest.Missions, mission =>
        {
            Assert.Contains(mission.Title, markdown, StringComparison.Ordinal);
            Assert.Contains(mission.EvidencePrompt, markdown, StringComparison.Ordinal);
            Assert.All(mission.Steps, step => Assert.Contains(step, markdown, StringComparison.Ordinal));
        });
        Assert.All(quest.Materials, material => Assert.Contains(material.Item, markdown, StringComparison.Ordinal));
        Assert.Contains(quest.Show.Audience, markdown, StringComparison.Ordinal);
        Assert.Contains("`quest_id` = `juice`", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void RenderFailure_AFailedRequest_ShowsTheCodeAndEveryReason()
    {
        var failure = new QuestGenerationFailure("generation.unsafe", "Not safe.", ["Hot stove.", "No adult."]);

        var markdown = QuestMarkdown.RenderFailure(EvalData.Request("x"), failure);

        Assert.StartsWith("> **Request `x`**", markdown, StringComparison.Ordinal);
        Assert.Contains("`generation.unsafe`", markdown, StringComparison.Ordinal);
        Assert.Contains("- Hot stove.", markdown, StringComparison.Ordinal);
        Assert.Contains("- No adult.", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WriteAsync_AFinishedRun_WritesSummaryJsonAndOneFilePerRequestInATimestampedFolder()
    {
        var logger = new CollectingAiCallLogger();
        var pipeline = new ScriptedPipeline(logger, EvalData.Pass(), EvalData.Fail(QuestGenerationErrorCodes.Unsafe));
        var requests = new[] { EvalData.Request("one"), EvalData.Request("two") };
        var run = await new EvalRunner(pipeline, logger).RunAsync(requests, 1m, null, CancellationToken.None);
        var summary = SummaryBuilder.Build(new RunInfo("claude-haiku-5-5", new DateTimeOffset(2026, 12, 10, 8, 30, 15, TimeSpan.Zero), 2), run);

        var folder = await ReportWriter.WriteAsync(_root, summary, run.Outcomes, CancellationToken.None);

        Assert.Equal(Path.Combine(_root, "20261210-083015-claude-haiku-5-5"), folder);
        Assert.StartsWith("# Quest generator eval", await File.ReadAllTextAsync(Path.Combine(folder, "summary.md")), StringComparison.Ordinal);
        Assert.Contains("No Quest was made", await File.ReadAllTextAsync(Path.Combine(folder, "quests", "two.md")), StringComparison.Ordinal);
        Assert.Contains("# Juice Lab", await File.ReadAllTextAsync(Path.Combine(folder, "quests", "one.md")), StringComparison.Ordinal);
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(folder, "summary.json")));
        Assert.Equal(1, json.RootElement.GetProperty("passed").GetInt32());
        Assert.Equal("FAIL", json.RootElement.GetProperty("verdict").GetString());
        Assert.Equal(2, json.RootElement.GetProperty("requests").GetArrayLength());
    }

    [Fact]
    public void FolderName_ModelWithOddCharacters_IsMadeSafeForAPath()
    {
        var summary = SummaryBuilder.Build(
            new RunInfo("vendor/model:1", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), 0),
            new RunResult([], [], StopReason.None));

        Assert.Equal("20260102-030405-vendor_model_1", ReportWriter.FolderName(summary));
    }

    [Fact]
    public async Task RenderSummary_AMixedRun_ShowsVerdictRatesRejectionsFlagsCostAndTheTable()
    {
        var logger = new CollectingAiCallLogger();
        var pipeline = new ScriptedPipeline(
            logger,
            EvalData.Pass(),
            EvalData.PassAfterRetry("request.minutesChanged"),
            EvalData.Fail(QuestGenerationErrorCodes.Unsafe, reasons: ["Hot stove."]));
        var requests = new[] { EvalData.Request("a"), EvalData.Request("b"), EvalData.Request("c") };
        var run = await new EvalRunner(pipeline, logger).RunAsync(requests, 1m, null, CancellationToken.None);
        var summary = SummaryBuilder.Build(new RunInfo("m", new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero), 3), run);

        var markdown = SummaryMarkdown.Render(summary);

        Assert.Contains("## Result: FAIL", markdown, StringComparison.Ordinal);
        Assert.Contains("2 of 3 = 66.7%", markdown, StringComparison.Ordinal);
        Assert.Contains("1 of 3 = 33.3%", markdown, StringComparison.Ordinal);
        Assert.Contains("the bar is 80%", markdown, StringComparison.Ordinal);
        Assert.Contains("- Attempt 1: `request.minutesChanged` x1", markdown, StringComparison.Ordinal);
        Assert.Contains("- `c`: Hot stove.", markdown, StringComparison.Ordinal);
        Assert.Contains("`b` attempt 1: request.minutesChanged", markdown, StringComparison.Ordinal);
        Assert.Contains("Total cost: US$", markdown, StringComparison.Ordinal);
        Assert.Contains("| a |", markdown, StringComparison.Ordinal);
        Assert.Contains("| c | music, food | 6 x 45 min | generation.unsafe |", markdown, StringComparison.Ordinal);
        Assert.Contains("quest-generation v1", markdown, StringComparison.Ordinal);
        Assert.Contains("safety-review v1", markdown, StringComparison.Ordinal);
    }
}
