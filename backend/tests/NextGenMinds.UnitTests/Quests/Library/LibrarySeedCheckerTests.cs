using System.Text.Json;
using System.Text.Json.Nodes;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Library.Seed;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.UnitTests.Quests.Library;

/// <summary>S5.3: a seed file is held to the same bar as a generated Quest (schema, rules, fidelity, request facts).</summary>
public sealed class LibrarySeedCheckerTests
{
    private static readonly LibrarySeedChecker _checker = new(
        QuestFixtures.Validator(),
        new RequestFidelityCheck(),
        new QuestRequestValidator(new BlockedTermScreen(QuestFixtures.Data.BlockedTerms)));

    // The Juice Lab v2 fixture was made for music + food, 6 sessions of 45 minutes.
    private static JsonObject ValidFile() => new()
    {
        ["interests"] = new JsonArray("music", "food"),
        ["sessions"] = 6,
        ["minutesPerSession"] = 45,
        ["ageBand"] = "9-12",
        ["quest"] = JsonNode.Parse(QuestFixtures.Json("juice-lab-v2.json")),
    };

    private static IReadOnlyList<string> Problems(JsonObject file)
    {
        var result = _checker.Check(file.ToJsonString());
        Assert.True(result.IsFailure, "The file should have been refused.");
        return result.Error;
    }

    [Fact]
    public void Check_AValidFile_ReturnsTheQuestAndTheRequestFacts()
    {
        var result = _checker.Check(ValidFile().ToJsonString());

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join(" | ", result.Error) : string.Empty);
        Assert.Equal(["music", "food"], result.Value.Interests);
        Assert.Equal((6, 45), (result.Value.Sessions, result.Value.MinutesPerSession));
        Assert.Equal("Juice Lab: The Fresh Stall", result.Value.Quest.Title);
        Assert.NotEqual(result.Value.QuestId, result.Value.RequestId);
    }

    [Fact]
    public void Check_TheSameQuestWithDifferentWhitespaceAndSource_GivesTheSameIds()
    {
        var first = _checker.Check(ValidFile().ToJsonString());
        var file = ValidFile();
        file["source"] = new JsonObject { ["evalRequestId"] = "music-food" };
        var second = _checker.Check(file.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        Assert.Equal(first.Value.QuestId, second.Value.QuestId);
        Assert.Equal(first.Value.RequestId, second.Value.RequestId);
    }

    [Fact]
    public void Check_TheJuiceLabFixture_KeepsTheIdsItWasFirstLoadedWith()
    {
        // Pinned: a loaded seed is recognised by these ids. If this fails, every seed file already in a database would
        // be inserted again as a duplicate library Quest.
        var result = _checker.Check(ValidFile().ToJsonString());

        Assert.Equal(Guid.Parse("4027ed54-6312-f715-5f3f-60ffc17812f8"), result.Value.QuestId);
        Assert.Equal(Guid.Parse("b87e82b5-d1ea-c315-7dae-8b72380e88a1"), result.Value.RequestId);
    }

    [Fact]
    public void Check_ADifferentQuest_GivesADifferentId()
    {
        var file = ValidFile();
        file["quest"]!["title"] = "Juice Lab: The Other Stall";

        Assert.NotEqual(_checker.Check(ValidFile().ToJsonString()).Value.QuestId, _checker.Check(file.ToJsonString()).Value.QuestId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void Check_TextThatIsNotASeedFile_IsRefusedWithAReason(string text)
    {
        var result = _checker.Check(text);

        Assert.True(result.IsFailure);
        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void Check_AnUnknownProperty_IsRefused()
    {
        var file = ValidFile();
        file["approvedBy"] = "me";

        Assert.NotEmpty(Problems(file));
    }

    [Fact]
    public void Check_AnInterestNotOnTheList_IsRefused()
    {
        var file = ValidFile();
        file["interests"] = new JsonArray("music", "tax-law");

        Assert.Contains(Problems(file), p => p.StartsWith("interests", StringComparison.Ordinal));
    }

    [Fact]
    public void Check_NoInterests_IsRefused()
    {
        var file = ValidFile();
        file["interests"] = new JsonArray();

        Assert.NotEmpty(Problems(file));
    }

    [Fact]
    public void Check_SessionsOutsideTheRequestLimits_IsRefused()
    {
        var file = ValidFile();
        file["sessions"] = 2;

        Assert.Contains(Problems(file), p => p.StartsWith("sessions", StringComparison.Ordinal));
    }

    [Fact]
    public void Check_AnAgeBandOtherThanTheLibrarys_IsRefused()
    {
        var file = ValidFile();
        file["ageBand"] = "5-8";

        Assert.Contains("ageBand must be 9-12.", Problems(file));
    }

    [Fact]
    public void Check_RequestFactsThatTheQuestDoesNotKeep_IsRefusedByTheFidelityCheck()
    {
        var file = ValidFile();
        file["interests"] = new JsonArray("music", "space");
        file["minutesPerSession"] = 30;

        var problems = Problems(file);

        Assert.Contains(problems, p => p.Contains(RequestFidelityCheck.InterestsChanged, StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains(RequestFidelityCheck.MinutesChanged, StringComparison.Ordinal));
    }

    [Fact]
    public void Check_AQuestThatBreaksAQuestRule_IsRefusedWithTheRuleCode()
    {
        var file = ValidFile();
        // A Quest with no Discover mission breaks the pillar rule, like a generated one would.
        var missions = file["quest"]!["missions"]!.AsArray();
        for (var i = missions.Count - 1; i >= 0; i--)
        {
            if (missions[i]!["pillar"]!.GetValue<string>() == "Discover")
            {
                missions.RemoveAt(i);
            }
        }

        Assert.Contains(Problems(file), p => p.Contains(QuestErrorCodes.PillarsMissing, StringComparison.Ordinal));
    }

    [Fact]
    public void Check_AQuestInTheOldSchemaVersion_IsRefused()
    {
        var file = ValidFile();
        file["quest"]!["schemaVersion"] = 1;

        Assert.Contains(Problems(file), p => p.Contains("coachQuestion", StringComparison.Ordinal));
    }

    [Fact]
    public void Check_AQuestWithABlockedActivity_IsRefused()
    {
        var file = ValidFile();
        file["quest"]!["adultSteps"]!.AsArray().Add("Light a campfire and let the child cook on an open flame.");

        Assert.Contains(Problems(file), p => p.Contains(QuestErrorCodes.ActivityBlocked, StringComparison.Ordinal));
    }
}
