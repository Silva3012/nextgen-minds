using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Evals;
using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Evals;

/// <summary>The eval report's coach-question metric (S3.3).</summary>
public sealed class CoachQuestionEvalTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);

    private static async Task<EvalSummary> BuildAsync(params Step[] steps)
    {
        var logger = new CollectingAiCallLogger();
        var requests = Enumerable.Range(1, steps.Length).Select(i => EvalData.Request($"r{i}")).ToList();
        var run = await new EvalRunner(new ScriptedPipeline(logger, steps), logger).RunAsync(requests, 100m, null, CancellationToken.None);
        return SummaryBuilder.Build(new RunInfo("test-model", _now, steps.Length), run);
    }

    [Fact]
    public async Task Build_EveryFirstDraftClean_HasAFullFirstAttemptCoachPassRate()
    {
        var summary = await BuildAsync(EvalData.Pass(), EvalData.Pass());

        Assert.Equal(2, summary.CoachQuestions.FirstAttemptPassed);
        Assert.Equal(1.0, summary.CoachQuestions.FirstAttemptPassRate, 3);
        Assert.Equal(1.0, summary.CoachQuestions.FinalPassRate, 3);
        Assert.Empty(summary.CoachQuestions.RejectionCodes);
    }

    [Fact]
    public async Task Build_FirstDraftsBrokeCoachRules_CountsThemAndTheirCodes()
    {
        var summary = await BuildAsync(
            EvalData.Pass(),
            EvalData.PassAfterRetry("coach.yesNo", "coach.tooLong"),
            EvalData.PassAfterRetry("time.sessionsExceeded"),
            EvalData.PassAfterRetry("coach.yesNo"));

        var coach = summary.CoachQuestions;
        Assert.Equal(2, coach.FirstAttemptPassed);
        Assert.Equal(4, coach.FirstAttemptRequests);
        Assert.Equal(0.5, coach.FirstAttemptPassRate, 3);
        Assert.Equal(2, coach.RejectionCodes["coach.yesNo"]);
        Assert.Equal(1, coach.RejectionCodes["coach.tooLong"]);
        Assert.False(coach.RejectionCodes.ContainsKey("time.sessionsExceeded"));
    }

    [Fact]
    public async Task Build_ReturnedV1Quest_DoesNotCountAsHavingEveryCoachQuestion()
    {
        var v1 = new Step(
            NextGenMinds.Api.Shared.Outcomes.Result<NextGenMinds.Api.Modules.Quests.Model.Quest, QuestGenerationFailure>.Success(QuestFixtures.JuiceLab()),
            [EvalData.Call(), EvalData.Call(AiPurposes.SafetyReview)]);

        var summary = await BuildAsync(EvalData.Pass(), v1);

        Assert.Equal(1, summary.CoachQuestions.QuestsWithEveryQuestion);
        Assert.Equal(2, summary.CoachQuestions.QuestsReturned);
        Assert.Equal(0.5, summary.CoachQuestions.FinalPassRate, 3);
    }

    [Theory]
    [InlineData("schema.invalid")]
    [InlineData("schema.unsupportedVersion")]
    public async Task Build_FirstDraftFailedParsing_IsLeftOutOfTheCoachDenominator(string schemaCode)
    {
        var summary = await BuildAsync(EvalData.Pass(), EvalData.PassAfterRetry(schemaCode));

        Assert.Equal(1, summary.CoachQuestions.FirstAttemptRequests);
        Assert.Equal(1, summary.CoachQuestions.FirstAttemptPassed);
        Assert.Equal(1.0, summary.CoachQuestions.FirstAttemptPassRate, 3);
    }

    [Fact]
    public async Task Build_ProviderFailureOnTheFirstAttempt_IsNotCountedAsACoachDraft()
    {
        var summary = await BuildAsync(
            EvalData.Pass(),
            EvalData.Fail(QuestGenerationErrorCodes.ProviderFailed, calls: [EvalData.Call(outcome: AiCallOutcomes.Timeout)]));

        Assert.Equal(1, summary.CoachQuestions.FirstAttemptRequests);
    }

    [Fact]
    public async Task Build_NoRequests_HasZeroRatesAndNoDivision()
    {
        var summary = await BuildAsync();

        Assert.Equal(0, summary.CoachQuestions.FirstAttemptPassRate);
        Assert.Equal(0, summary.CoachQuestions.FinalPassRate);
    }

    [Fact]
    public async Task Render_Summary_ShowsTheCoachQuestionSection()
    {
        var summary = await BuildAsync(EvalData.Pass(), EvalData.PassAfterRetry("coach.yesNo"));

        var markdown = SummaryMarkdown.Render(summary);

        Assert.Contains("## Coach questions", markdown, StringComparison.Ordinal);
        Assert.Contains("Coach-question pass rate, first attempt", markdown, StringComparison.Ordinal);
        Assert.Contains("1 of 2 = 50%", markdown, StringComparison.Ordinal);
        Assert.Contains("`coach.yesNo` x1", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SummaryJson_Always_IncludesTheCoachQuestionNumbers()
    {
        var summary = await BuildAsync(EvalData.Pass());

        var json = System.Text.Json.JsonSerializer.Serialize(summary, System.Text.Json.JsonSerializerOptions.Web);

        Assert.Contains("\"coachQuestions\"", json, StringComparison.Ordinal);
        Assert.Contains("\"firstAttemptPassRate\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void RenderQuest_V2Quest_ShowsEachCoachQuestionForTheRaters()
    {
        var markdown = QuestMarkdown.Render(EvalData.Request("juice"), QuestFixtures.JuiceLabV2());

        Assert.Contains("**Coach question:** Why would a price that is too low or too high be a problem?", markdown, StringComparison.Ordinal);
    }
}
