using NextGenMinds.Evals;

namespace NextGenMinds.UnitTests.Evals;

public sealed class RatingsSummariserTests
{
    private const string Header = "quest_id,rater_role,usable_without_edits,age_fit,fun,four_pillars_real,cheap_and_safe,child_does_the_work,privacy_ok,comments";

    private static string Csv(params string[] rows) => string.Join('\n', [Header, .. rows]);

    private static string Row(string quest, string usable, string role = "parent", string childWork = "yes", string privacy = "yes") =>
        $"{quest},{role},{usable},4,5,3,4,{childWork},{privacy},";

    [Fact]
    public void Summarise_MajorityYes_MakesTheQuestUsable()
    {
        var result = RatingsSummariser.Summarise(Csv(Row("a", "yes"), Row("a", "yes", "teacher"), Row("a", "no")));

        var quest = Assert.Single(result.Value.Quests);
        Assert.Equal((3, 2, true), (quest.Raters, quest.UsableVotes, quest.Usable));
    }

    [Fact]
    public void Summarise_HalfYes_IsNotAMajority()
    {
        var result = RatingsSummariser.Summarise(Csv(Row("a", "yes"), Row("a", "no")));

        Assert.False(result.Value.Quests[0].Usable);
    }

    [Fact]
    public void Summarise_FourOfFiveQuestsUsable_PassesTheBar()
    {
        string[] yesIds = ["a", "b", "c", "d"];
        var rows = yesIds.Select(id => Row(id, "yes")).Append(Row("e", "no")).ToArray();

        var summary = RatingsSummariser.Summarise(Csv(rows)).Value;

        Assert.Equal(4, summary.QuestsUsable);
        Assert.Equal(0.8, summary.UsableShare, 3);
        Assert.Equal("PASS", summary.Verdict);
    }

    [Fact]
    public void Summarise_ThreeOfFiveQuestsUsable_FailsTheBar()
    {
        string[] yesIds = ["a", "b", "c"];
        var rows = yesIds.Select(id => Row(id, "yes")).Append(Row("d", "no")).Append(Row("e", "no")).ToArray();

        Assert.Equal("FAIL", RatingsSummariser.Summarise(Csv(rows)).Value.Verdict);
    }

    [Fact]
    public void Summarise_Scores_AreAveragedAndNosAreCounted()
    {
        var summary = RatingsSummariser.Summarise(Csv(
            "a,parent,yes,5,5,5,5,yes,yes,",
            "a,teacher,yes,3,1,3,1,no,no,\"fine, but long\"")).Value;

        var quest = summary.Quests[0];
        Assert.Equal((4d, 3d, 4d, 3d), (quest.AgeFit, quest.Fun, quest.FourPillarsReal, quest.CheapAndSafe));
        Assert.Equal((1, 1), (quest.ChildDoesTheWorkNo, quest.PrivacyNo));
    }

    [Fact]
    public void Summarise_ExampleRowOnly_SaysThereAreNoRatings()
    {
        var result = RatingsSummariser.Summarise(Csv("EXAMPLE,parent,yes,4,5,4,5,yes,yes,\"Example, ignored\""));

        Assert.True(result.IsFailure);
        Assert.Contains("no ratings", result.Error[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Summarise_TheCommittedTemplate_ParsesAndHasNoRatingsYet()
    {
        var path = Path.Combine(EvalPaths.FindEvalsRoot(AppContext.BaseDirectory), "quest-set", "ratings.csv");

        var result = RatingsSummariser.Summarise(File.ReadAllText(path));

        Assert.True(result.IsFailure);
        Assert.Contains("no ratings", result.Error[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Summarise_BadValues_ListsEveryProblemWithItsLine()
    {
        var result = RatingsSummariser.Summarise(Csv("a,parent,maybe,4,5,3,4,yes,yes,", "b,uncle,yes,9,5,3,4,yes,yes,"));

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, line => line.StartsWith("Line 2: usable_without_edits", StringComparison.Ordinal));
        Assert.Contains(result.Error, line => line.StartsWith("Line 3: rater_role", StringComparison.Ordinal));
        Assert.Contains(result.Error, line => line.StartsWith("Line 3: age_fit", StringComparison.Ordinal));
    }

    [Fact]
    public void Summarise_MissingColumn_IsReported()
    {
        var result = RatingsSummariser.Summarise("quest_id,rater_role\na,parent");

        Assert.Contains("usable_without_edits", result.Error[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Summarise_ColumnsInAnotherOrderAndMixedCase_AreRead()
    {
        var csv = "Rater_Role,Quest_Id,usable_without_edits,age_fit,fun,four_pillars_real,cheap_and_safe,child_does_the_work,privacy_ok\nparent,a,YES,4,5,3,4,Yes,yes";

        var result = RatingsSummariser.Summarise(csv);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.Quests[0].Usable);
    }

    [Fact]
    public void Read_QuotedFieldsWithCommasQuotesAndNewlines_AreOneField()
    {
        var rows = CsvReader.Read("a,\"b, \"\"c\"\"\nd\",e\r\n\r\nf,g,h\n");

        Assert.Equal(2, rows.Count);
        Assert.Equal(["a", "b, \"c\"\nd", "e"], rows[0]);
        Assert.Equal(["f", "g", "h"], rows[1]);
    }

    [Fact]
    public void Render_ASummary_ShowsTheShareAndTheVerdict()
    {
        var summary = RatingsSummariser.Summarise(Csv(Row("a", "yes"), Row("b", "no"))).Value;

        var text = RatingsMarkdown.Render(summary);

        Assert.Contains("Usable without edits: 1 of 2 rated Quests = 50%.", text, StringComparison.Ordinal);
        Assert.Contains("Result: FAIL (the bar is 80%).", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_SampleFile_PrintsTheSummaryAndExitsByTheVerdict()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, Csv(Row("a", "yes")));
            using var output = new StringWriter();
            using var error = new StringWriter();

            var code = await new RatingsCommand(output, error).ExecuteAsync(path, CancellationToken.None);

            Assert.Equal(0, code);
            Assert.Contains("PASS", output.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ExecuteAsync_MissingFile_ExitsTwo()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = await new RatingsCommand(output, error).ExecuteAsync("/nope/missing.csv", CancellationToken.None);

        Assert.Equal(2, code);
    }
}
