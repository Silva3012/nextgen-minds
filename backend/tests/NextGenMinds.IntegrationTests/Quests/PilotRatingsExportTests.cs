extern alias evals;

using evals::NextGenMinds.Evals;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>S5.3: the ratings export reads the real tables and writes stars, words and the Quest title, and no family detail.</summary>
public sealed class PilotRatingsExportTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>
{
    private readonly QuestRequestApiFixture _fixture = fixture;

    private async Task RateAsync(Guid familyId, Guid questId, int stars, string? comment)
    {
        var commentSql = comment is null ? "NULL" : $"'{comment.Replace("'", "''", StringComparison.Ordinal)}'";
        await _fixture.ExecuteAsync($"""
            INSERT INTO quests."QuestRatings" ("Id", "FamilyId", "QuestId", "RatedQuestId", "Stars", "Comment", "CreatedAt", "UpdatedAt", "RatedByUserId")
            VALUES ('{Guid.NewGuid()}', '{familyId}', '{questId}', '{questId}', {stars}, {commentSql}, '2027-01-15T10:30:00Z', '2027-01-15T10:30:00Z', '{Guid.NewGuid()}')
            """);
    }

    [Fact]
    public async Task Export_RatingsOfAFamily_ComeOutWithTitleStarsAndCommentButNoFamilyOrChildDetail()
    {
        var child = await _fixture.NewChildAsync("Zanele");
        var (questId, _) = await _fixture.NewAssignmentAsync(child);
        var familyId = (await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM quests."Quests" WHERE "Id" = '{questId}'"""))!;
        var title = (await _fixture.ScalarAsync<string>($"""SELECT "Content" ->> 'title' FROM quests."Quests" WHERE "Id" = '{questId}'"""))!;
        await RateAsync(familyId, questId, 5, "Loved it, the stall was a hit");
        await RateAsync(Guid.NewGuid(), questId, 2, "mail me a@b.com");
        var path = Path.Combine(Path.GetTempPath(), "pilot-ratings-" + Guid.NewGuid().ToString("N"), "ratings-pilot.csv");
        var output = new StringWriter();

        try
        {
            var code = await new ExportRatingsCommand(new PostgresPilotRatingSource(_fixture.ConnectionString), output, new StringWriter())
                .ExecuteAsync(path, CancellationToken.None);

            Assert.Equal(0, code);
            var text = await File.ReadAllTextAsync(path);
            var rows = CsvReader.Read(text);
            Assert.Equal(["quest_id", "quest_title", "stars", "comment", "rated_on"], rows[0]);
            Assert.Equal(3, rows.Count);
            Assert.Contains(rows, r => r.SequenceEqual([questId.ToString(), title, "5", "Loved it, the stall was a hit", "2027-01-15"]));
            Assert.Contains(rows, r => r.SequenceEqual([questId.ToString(), title, "2", RatingCommentScreen.Withheld, "2027-01-15"]));
            Assert.DoesNotContain("a@b.com", text, StringComparison.Ordinal);
            Assert.DoesNotContain(familyId.ToString(), text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Zanele", text, StringComparison.Ordinal);
            Assert.Contains("1 comment(s)", output.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Fact]
    public async Task Export_ARatingWhoseQuestWasDeleted_StillExportsWithoutATitle()
    {
        await RateAsync(Guid.NewGuid(), Guid.NewGuid(), 3, null);

        var ratings = await new PostgresPilotRatingSource(_fixture.ConnectionString).ReadAsync(CancellationToken.None);

        Assert.Contains(ratings, r => r.QuestTitle is null && r.Stars == 3 && r.Comment is null);
    }

    [Fact]
    public async Task Export_ADatabaseThatCannotBeReached_ExitsWith2AndNeverPrintsTheConnectionString()
    {
        const string secret = "S3cretPassw0rd";
        var error = new StringWriter();

        var code = await new ExportRatingsCommand(
                new PostgresPilotRatingSource($"Host=127.0.0.1;Port=1;Database=x;Username=u;Password={secret};Timeout=2"),
                new StringWriter(),
                error)
            .ExecuteAsync(Path.Combine(Path.GetTempPath(), "never.csv"), CancellationToken.None);

        Assert.Equal(2, code);
        Assert.DoesNotContain(secret, error.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "never.csv")));
    }
}
