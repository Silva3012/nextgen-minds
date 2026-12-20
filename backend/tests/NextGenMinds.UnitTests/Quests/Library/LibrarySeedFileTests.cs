using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Library.Seed;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.UnitTests.Quests.Library;

public sealed class LibrarySeedFileTests
{
    [Fact]
    public void ToJson_ThenParse_KeepsTheRequestFactsAndTheQuest()
    {
        var quest = QuestFixtures.JuiceLabV2();
        var source = new LibrarySeedSource("music-food", "claude-haiku-5-5", new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero));

        var text = LibrarySeedFile.Create(["music", "food"], 6, 45, quest, source).ToJson();
        var parsed = LibrarySeedFile.Parse(text);

        Assert.True(parsed.IsSuccess);
        Assert.Equal(["music", "food"], parsed.Value.Interests);
        Assert.Equal((6, 45, "9-12"), (parsed.Value.Sessions, parsed.Value.MinutesPerSession, parsed.Value.AgeBand));
        Assert.Equal(source, parsed.Value.Source);
        Assert.Contains("\"minutesPerSession\": 45", text, StringComparison.Ordinal);
        Assert.Equal(quest.Title, parsed.Value.Quest.GetProperty("title").GetString());
    }

    [Fact]
    public void ToJson_AFileTheEvalRunnerWrites_PassesTheSeedCheckerAsItIs()
    {
        var quest = QuestFixtures.JuiceLabV2();
        var text = LibrarySeedFile.Create(["music", "food"], 6, 45, quest).ToJson();
        var checker = new LibrarySeedChecker(
            QuestFixtures.Validator(),
            new RequestFidelityCheck(),
            new QuestRequestValidator(new BlockedTermScreen(QuestFixtures.Data.BlockedTerms)));

        var result = checker.Check(text);

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join(" | ", result.Error) : string.Empty);
    }

    [Fact]
    public void ToJson_AQuestWithNoSource_LeavesTheSourceOut()
    {
        var text = LibrarySeedFile.Create(["music"], 6, 45, QuestFixtures.JuiceLabV2()).ToJson();

        Assert.DoesNotContain("source", text, StringComparison.Ordinal);
    }
}
