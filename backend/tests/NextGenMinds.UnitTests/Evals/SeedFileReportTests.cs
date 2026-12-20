using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Library.Seed;
using NextGenMinds.Evals;
using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Evals;

/// <summary>S5.3: each Quest that passed is also written as a library seed file, so Ntsika can copy it across as it is.</summary>
public sealed class SeedFileReportTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "evals-seed-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task WriteAsync_APassedQuest_WritesASeedFileWithTheRequestFactsAndSource()
    {
        var logger = new CollectingAiCallLogger();
        var pipeline = new ScriptedPipeline(logger, EvalData.Pass());
        var run = await new EvalRunner(pipeline, logger).RunAsync([EvalData.Request("music-food")], 1m, null, CancellationToken.None);
        var generatedAt = new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
        var summary = SummaryBuilder.Build(new RunInfo("claude-haiku-5-5", generatedAt, 1), run);

        var folder = await ReportWriter.WriteAsync(_root, summary, run.Outcomes, CancellationToken.None);

        var text = await File.ReadAllTextAsync(Path.Combine(folder, "quests", "music-food.json"));
        var file = LibrarySeedFile.Parse(text).Value;
        Assert.Equal(["music", "food"], file.Interests);
        Assert.Equal((6, 45, "9-12"), (file.Sessions, file.MinutesPerSession, file.AgeBand));
        Assert.Equal(new LibrarySeedSource("music-food", "claude-haiku-5-5", generatedAt), file.Source);
        Assert.Equal("Juice Lab: The Fresh Stall", file.Quest.GetProperty("title").GetString());
        Assert.Equal(2, file.Quest.GetProperty("schemaVersion").GetInt32());
    }

    [Fact]
    public async Task WriteAsync_TheQuestJson_PassesTheValidatorAndKeepsEveryMission()
    {
        var logger = new CollectingAiCallLogger();
        var run = await new EvalRunner(new ScriptedPipeline(logger, EvalData.Pass()), logger)
            .RunAsync([EvalData.Request("a")], 1m, null, CancellationToken.None);
        var summary = SummaryBuilder.Build(new RunInfo("m", new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero), 1), run);

        var folder = await ReportWriter.WriteAsync(_root, summary, run.Outcomes, CancellationToken.None);

        var raw = LibrarySeedFile.Parse(await File.ReadAllTextAsync(Path.Combine(folder, "quests", "a.json"))).Value.Quest.GetRawText();
        var validated = QuestFixtures.Validator().Validate(raw);
        Assert.True(validated.IsSuccess);
        Assert.Equal(QuestFixtures.JuiceLabV2().Missions.Select(m => m.Title), validated.Value.Missions.Select(m => m.Title));
    }

    [Fact]
    public async Task WriteAsync_AFailedRequest_WritesNoSeedFile()
    {
        var logger = new CollectingAiCallLogger();
        var pipeline = new ScriptedPipeline(logger, EvalData.Fail(QuestGenerationErrorCodes.Unsafe));
        var run = await new EvalRunner(pipeline, logger).RunAsync([EvalData.Request("bad")], 1m, null, CancellationToken.None);
        var summary = SummaryBuilder.Build(new RunInfo("m", new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero), 1), run);

        var folder = await ReportWriter.WriteAsync(_root, summary, run.Outcomes, CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(folder, "quests", "bad.md")));
        Assert.False(File.Exists(Path.Combine(folder, "quests", "bad.json")));
    }
}
