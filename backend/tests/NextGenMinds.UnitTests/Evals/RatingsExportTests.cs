using NextGenMinds.Evals;

namespace NextGenMinds.UnitTests.Evals;

/// <summary>S5.3: the pilot ratings export keeps stars and words, drops every id of a family, and screens comments again.</summary>
public sealed class RatingsExportTests : IDisposable
{
    private static readonly Guid _quest = new("11111111-2222-3333-4444-555555555555");

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ratings-export-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static PilotRating Rating(string? comment, int stars = 4, string? title = "Juice Lab") =>
        new(_quest, title, stars, comment, new DateOnly(2027, 1, 15));

    [Theory]
    [InlineData("Loved it, took 3 sessions")]
    [InlineData("Great fun for ages 9 to 12")]
    [InlineData("")]
    public void Screen_OrdinaryWords_AreKept(string comment) =>
        Assert.Equal(comment, RatingCommentScreen.Screen(comment));

    [Theory]
    [InlineData("email me at someone@example.com")]
    [InlineData("see www.example.com for photos")]
    [InlineData("call 082 123 4567 about it")]
    [InlineData("call +27821234567")]
    [InlineData("whatsapp 082-123-4567")]
    public void Screen_ContactDetails_WithholdsTheWholeComment(string comment) =>
        Assert.Equal(RatingCommentScreen.Withheld, RatingCommentScreen.Screen(comment));

    [Fact]
    public void Screen_NoComment_IsEmpty() =>
        Assert.Equal(string.Empty, RatingCommentScreen.Screen(null));

    [Fact]
    public void Render_ARating_HasTheFiveColumnsAndNothingThatNamesAFamily()
    {
        var (text, withheld) = PilotRatingsCsv.Render([Rating("Good, but long")]);

        Assert.Equal(
            $"quest_id,quest_title,stars,comment,rated_on\n{_quest},Juice Lab,4,\"Good, but long\",2027-01-15\n",
            text);
        Assert.Equal(0, withheld);
    }

    [Fact]
    public void Render_AQuestThatNoLongerExists_SaysSo()
    {
        var (text, _) = PilotRatingsCsv.Render([Rating(null, title: null)]);

        Assert.Contains("(Quest no longer exists)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_ACommentWithContactDetails_IsWithheldAndCounted()
    {
        var (text, withheld) = PilotRatingsCsv.Render([Rating("mail a@b.com"), Rating("fine")]);

        Assert.DoesNotContain("a@b.com", text, StringComparison.Ordinal);
        Assert.Contains(RatingCommentScreen.Withheld, text, StringComparison.Ordinal);
        Assert.Equal(1, withheld);
    }

    [Theory]
    [InlineData("=HYPERLINK(\"x\")", "'=HYPERLINK")]
    [InlineData("+1 later", "'+1 later")]
    [InlineData("-5 stars", "'-5 stars")]
    public void Render_ACommentThatLooksLikeAFormula_IsNeutralised(string comment, string expected)
    {
        var (text, _) = PilotRatingsCsv.Render([Rating(comment)]);

        Assert.Contains(expected, text, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_QuotesAndLineBreaks_AreEscaped()
    {
        var (text, _) = PilotRatingsCsv.Render([Rating("said \"wow\"\nand more")]);

        Assert.Contains("\"said \"\"wow\"\"\nand more\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_TheCsv_IsNotAcceptedAsTheRaterSheet()
    {
        // A family gives stars and words, not the eight rater questions: the --ratings summary must not read it as if it did.
        var (text, _) = PilotRatingsCsv.Render([Rating("ok")]);

        Assert.True(RatingsSummariser.Summarise(text).IsFailure);
    }

    [Fact]
    public void Parse_ConnectionAndOut_AreRead()
    {
        var parsed = ExportRatingsArguments.Parse(["--connection", "Host=x", "--out", "r.csv"], null);

        Assert.Equal(new ExportRatingsArguments("Host=x", "r.csv"), parsed.Value);
    }

    [Fact]
    public void Parse_NoConnectionOption_UsesTheEnvironmentVariable()
    {
        var parsed = ExportRatingsArguments.Parse([], "Host=from-env");

        Assert.Equal(new ExportRatingsArguments("Host=from-env", null), parsed.Value);
    }

    [Theory]
    [InlineData("--connection")]
    [InlineData("--nope")]
    public void Parse_BadArguments_AreRefused(string argument) =>
        Assert.True(ExportRatingsArguments.Parse([argument], null).IsFailure);

    [Fact]
    public void Parse_NoConnectionAnywhere_IsRefused() =>
        Assert.True(ExportRatingsArguments.Parse(["--out", "r.csv"], null).IsFailure);

    [Fact]
    public async Task Execute_Ratings_WritesTheFileAndReportsTheCounts()
    {
        var output = new StringWriter();
        var path = Path.Combine(_folder, "nested", "ratings-pilot.csv");

        var code = await new ExportRatingsCommand(new FakeSource([Rating("fine"), Rating("a@b.com")]), output, new StringWriter())
            .ExecuteAsync(path, CancellationToken.None);

        Assert.Equal(ExitCodes.BarMet, code);
        Assert.Equal(3, (await File.ReadAllLinesAsync(path)).Length);
        Assert.Contains("Wrote 2 rating(s)", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("1 comment(s)", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Execute_TheDatabaseCannotBeRead_ExitsWith2AndWritesNothing()
    {
        var error = new StringWriter();
        var path = Path.Combine(_folder, "ratings-pilot.csv");

        var code = await new ExportRatingsCommand(new FakeSource(new InvalidOperationException("no route to host")), new StringWriter(), error)
            .ExecuteAsync(path, CancellationToken.None);

        Assert.Equal(ExitCodes.CouldNotRun, code);
        Assert.Contains("no route to host", error.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(path));
    }

    private sealed class FakeSource : IPilotRatingSource
    {
        private readonly IReadOnlyList<PilotRating> _ratings = [];
        private readonly Exception? _failure;

        public FakeSource(IReadOnlyList<PilotRating> ratings) => _ratings = ratings;

        public FakeSource(Exception failure) => _failure = failure;

        public Task<IReadOnlyList<PilotRating>> ReadAsync(CancellationToken cancellationToken) =>
            _failure is null ? Task.FromResult(_ratings) : Task.FromException<IReadOnlyList<PilotRating>>(_failure);
    }
}
