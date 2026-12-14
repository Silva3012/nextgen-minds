using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class CoachQuestionRuleTests
{
    private static Quest WithQuestion(string? question) =>
        QuestFixtures.JuiceLabV2().WithMission(1, m => m with { CoachQuestion = question });

    private static string Words(int count) => string.Join(' ', Enumerable.Repeat("word", count));

    // Shape

    [Fact]
    public void Shape_AllFixtureQuestions_Pass() =>
        Assert.Empty(new CoachQuestionShapeRule().Evaluate(QuestFixtures.JuiceLabV2()));

    [Fact]
    public void Shape_V1QuestWithNoCoachQuestions_Passes() =>
        Assert.Empty(new CoachQuestionShapeRule().Evaluate(QuestFixtures.JuiceLab()));

    [Theory]
    [InlineData("Why do you think the shiny side faces in.")]
    [InlineData("Think about why the shiny side faces in")]
    [InlineData("Why does it face in? What if it faced out?")]
    [InlineData("Why does it face in? Think about it.")]
    [InlineData("Why does it face in?  Think about it")]
    public void Shape_NotExactlyOneQuestionEndingInQuestionMark_ReturnsNotOneQuestion(string question)
    {
        var error = Assert.Single(new CoachQuestionShapeRule().Evaluate(WithQuestion(question)));

        Assert.Equal(QuestErrorCodes.CoachNotOneQuestion, error.Code);
        Assert.Equal("missions[1].coachQuestion", error.Path);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Shape_BlankQuestion_ReturnsBlank(string question)
    {
        var error = Assert.Single(new CoachQuestionShapeRule().Evaluate(WithQuestion(question)));

        Assert.Equal(QuestErrorCodes.CoachBlank, error.Code);
    }

    // Length

    [Fact]
    public void Length_TwoShortSentences_Passes() =>
        Assert.Empty(new CoachQuestionLengthRule(QuestFixtures.DefaultOptions).Evaluate(WithQuestion("Look at your work. Why is the top flat?")));

    [Fact]
    public void Length_ThreeSentences_ReturnsTooManySentences()
    {
        var quest = WithQuestion("Look at it. Think about it. Why is the top flat?");

        var error = Assert.Single(new CoachQuestionLengthRule(QuestFixtures.DefaultOptions).Evaluate(quest));

        Assert.Equal(QuestErrorCodes.CoachTooManySentences, error.Code);
    }

    [Fact]
    public void Length_ThirtyWords_Passes() =>
        Assert.Empty(new CoachQuestionLengthRule(QuestFixtures.DefaultOptions).Evaluate(WithQuestion(Words(30) + "?")));

    [Fact]
    public void Length_ThirtyOneWords_ReturnsTooLong()
    {
        var error = Assert.Single(new CoachQuestionLengthRule(QuestFixtures.DefaultOptions).Evaluate(WithQuestion(Words(31) + "?")));

        Assert.Equal(QuestErrorCodes.CoachTooLong, error.Code);
    }

    [Fact]
    public void ReadingLevel_CoachSentenceOverFifteenWords_ReturnsSentenceTooLong()
    {
        var error = Assert.Single(new ReadingLevelRule(QuestFixtures.DefaultOptions).Evaluate(WithQuestion("Why " + Words(15) + "?")));

        Assert.Equal(QuestErrorCodes.ReadingSentenceTooLong, error.Code);
        Assert.Equal("missions[1].coachQuestion", error.Path);
    }

    // Open

    [Theory]
    [InlineData("Is the shiny side better?")]
    [InlineData("Are the colours the same?")]
    [InlineData("Do you think it will fall?")]
    [InlineData("Does the box feel strong?")]
    [InlineData("Can you make it taller?")]
    [InlineData("Did it work?")]
    [InlineData("Will it float?")]
    [InlineData("Would a bigger box help?")]
    [InlineData("  can you make it taller?")]
    public void Open_YesNoQuestion_ReturnsYesNo(string question)
    {
        var error = Assert.Single(new CoachQuestionOpenRule(QuestFixtures.Data).Evaluate(WithQuestion(question)));

        Assert.Equal(QuestErrorCodes.CoachYesNo, error.Code);
        Assert.Equal("missions[1].coachQuestion", error.Path);
    }

    [Theory]
    [InlineData("Why do you think the shiny side should face in?")]
    [InlineData("What would happen with dark paper instead?")]
    [InlineData("How could you make it stronger?")]
    [InlineData("Think of your best idea. What makes it special?")]
    public void Open_OpenQuestion_Passes(string question) =>
        Assert.Empty(new CoachQuestionOpenRule(QuestFixtures.Data).Evaluate(WithQuestion(question)));

    // Personal details

    [Theory]
    [InlineData("What is your name and why did you pick it?", "your name")]
    [InlineData("Why is your address on the sign?", "address")]
    [InlineData("Which school do you go to and why?", "which school")]
    [InlineData("What is your phone number?", "phone")]
    [InlineData("How would a selfie help your sign?", "selfie")]
    [InlineData("Why not put a photo of you on it?", "photo of you")]
    [InlineData("Why would people ask for your Email?", "email")]
    public void PersonalDetails_AsksForADetail_ReturnsPersonalDetails(string question, string term)
    {
        var error = Assert.Single(new CoachQuestionPersonalDetailsRule(QuestFixtures.Data).Evaluate(WithQuestion(question)));

        Assert.Equal(QuestErrorCodes.CoachPersonalDetails, error.Code);
        Assert.Contains(term, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PersonalDetails_AddressUsedInnocently_IsStillFlagged_BecauseTheScanIsWholeWordAndCautious()
    {
        // Documented behaviour: "address" is blocked as a whole word, even in "address a problem".
        // The generator is told not to use it (prompt v3), and a retry rewrites the question.
        var error = Assert.Single(new CoachQuestionPersonalDetailsRule(QuestFixtures.Data).Evaluate(WithQuestion("How would you address a rude customer?")));

        Assert.Equal(QuestErrorCodes.CoachPersonalDetails, error.Code);
    }

    [Theory]
    [InlineData("Why did you choose that colour for the background?")]
    [InlineData("What would a customer say about your sign?")]
    [InlineData("How could a smartphone-sized box help?")]
    public void PersonalDetails_InnocentWordsThatContainATerm_Pass(string question) =>
        Assert.Empty(new CoachQuestionPersonalDetailsRule(QuestFixtures.Data).Evaluate(WithQuestion(question)));

    [Fact]
    public void PersonalDetails_AllFixtureQuestions_Pass() =>
        Assert.Empty(new CoachQuestionPersonalDetailsRule(QuestFixtures.Data).Evaluate(QuestFixtures.JuiceLabV2()));

    // The existing scans cover the coach question as child-facing text

    [Fact]
    public void BlockedActivities_BlockedTermInCoachQuestion_IsReportedAtItsPath()
    {
        var quest = WithQuestion("Why would a hot stove help your juice?");

        var errors = new BlockedActivitiesRule(QuestFixtures.Data).Evaluate(quest);

        Assert.Contains(errors, e => e.Code == QuestErrorCodes.ActivityBlocked && e.Path == "missions[1].coachQuestion");
    }

    // Mission key (schema v2)

    [Theory]
    [InlineData("M1")]
    [InlineData("1m")]
    [InlineData("mission one")]
    [InlineData("m-1")]
    [InlineData("a234567890123456789012")]
    public void MissionKey_V2KeyOutsideTheFormat_ReturnsInvalidMissionKey(string key)
    {
        var quest = QuestFixtures.JuiceLabV2().WithMission(0, m => m with { Key = key });

        var error = Assert.Single(new MissionKeyRule().Evaluate(quest));

        Assert.Equal(QuestErrorCodes.SchemaInvalidMissionKey, error.Code);
        Assert.Equal("missions[0].key", error.Path);
    }

    [Fact]
    public void MissionKey_V2KeysInTheFormat_Pass() =>
        Assert.Empty(new MissionKeyRule().Evaluate(QuestFixtures.JuiceLabV2().WithMission(0, m => m with { Key = "a2345678901234567890" })));

    [Fact]
    public void MissionKey_V1QuestWithAnOldStyleKey_IsNotChecked() =>
        Assert.Empty(new MissionKeyRule().Evaluate(QuestFixtures.JuiceLab().WithMission(0, m => m with { Key = "Mission-1" })));

    // Whole validator

    [Fact]
    public void Validate_V2JuiceLab_Passes() =>
        Assert.True(QuestFixtures.Validator().Validate(QuestFixtures.Json("juice-lab-v2.json")).IsSuccess);

    [Fact]
    public void Validate_V1JuiceLab_StillPassesWithNoCoachQuestions()
    {
        var result = QuestFixtures.Validator().Validate(QuestFixtures.Json("juice-lab.json"));

        Assert.True(result.IsSuccess);
        Assert.All(result.Value.Missions, m => Assert.Null(m.CoachQuestion));
    }
}
