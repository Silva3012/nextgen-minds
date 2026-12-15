using System.Net;
using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>S4.4: a parent rates the family's finished projects, and the library uses the ratings.</summary>
public sealed class QuestRatingEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private static readonly string[] _footballOnly = ["football"];

    private readonly QuestRequestApiFixture _fixture = fixture;

    // Earlier tests leave jobs and library Quests behind. Retire the old ones so each test sees only what it made.
    public async Task InitializeAsync()
    {
        await _fixture.StartCleanAsync();
        await _fixture.ExecuteAsync("""UPDATE quests."Quests" SET "Status" = 'Rejected' WHERE "Status" = 'Approved'""");
        await _fixture.ExecuteAsync("""DELETE FROM insights."AiCallLogs" """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<CookieClient> ParentOfAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        return parent;
    }

    /// <summary>A project the child made through the AI path, sent and approved. Not finished yet. Returns the Quest id.</summary>
    private async Task<Guid> ApprovedQuestAsync(QuestRequestApiFixture.ChildLogin child, string[]? interests = null)
    {
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(interests));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);
        var questId = done.GetProperty("questId").GetGuid();
        return await SendAndApproveAsync(child, questId);
    }

    private async Task<Guid> SendAndApproveAsync(QuestRequestApiFixture.ChildLogin child, Guid questId)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);
        var parent = await ParentOfAsync(child);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);
        return questId;
    }

    /// <summary>The same as finishing every mission: the assignment is Completed. (The mission player has its own tests.)</summary>
    private Task FinishAsync(Guid questId) =>
        _fixture.ExecuteAsync(
            $"""UPDATE missions."QuestAssignments" SET "Status" = 'Completed', "CompletedAt" = '{_fixture.Clock.GetUtcNow():O}' WHERE "QuestId" = '{questId}'""");

    private async Task<Guid> FinishedQuestAsync(QuestRequestApiFixture.ChildLogin child, string[]? interests = null)
    {
        var questId = await ApprovedQuestAsync(child, interests);
        await FinishAsync(questId);
        return questId;
    }

    private static Task<HttpResponseMessage> RateAsync(CookieClient parent, Guid questId, int stars, string? comment = null) =>
        parent.PutAsync($"/quests/{questId}/rating", new { stars, comment });

    private static async Task<JsonElement> ListAsync(CookieClient parent)
    {
        var response = await parent.GetAsync("/parent/ratings");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await CookieClient.ReadAsync(response);
    }

    private static async Task<string?> MatchedLibraryIdAsync(QuestRequestApiFixture.ChildLogin child, string[]? interests = null)
    {
        var response = await child.Client.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody(interests ?? ["football"]));
        return response.StatusCode == HttpStatusCode.NoContent
            ? null
            : (await CookieClient.ReadAsync(response)).GetProperty("libraryQuestId").GetString();
    }

    private Task RetireAsync(string questId) =>
        _fixture.ExecuteAsync($"""UPDATE quests."Quests" SET "Status" = 'Rejected' WHERE "Id" = '{questId}'""");

    [Fact]
    public async Task Rate_FinishedProject_Returns204AndListsItWithTheStars()
    {
        var child = await _fixture.NewChildAsync("Thandi");
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await RateAsync(parent, questId, 4, "  Loved the juice.  ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var item = Assert.Single((await ListAsync(parent)).EnumerateArray());
        Assert.Equal(questId, item.GetProperty("questId").GetGuid());
        Assert.Equal("Thandi", item.GetProperty("childName").GetString());
        Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("questTitle").GetString()));
        Assert.Equal(4, item.GetProperty("stars").GetInt32());
        Assert.Equal("Loved the juice.", item.GetProperty("comment").GetString());
        Assert.Equal(
            ["childName", "comment", "finishedAt", "questId", "questTitle", "stars"],
            item.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Rate_AgainForTheSameQuest_ReplacesTheRating()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, questId, 2, "meh")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, questId, 5)).StatusCode);

        Assert.Equal(1L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRatings" WHERE "QuestId" = '{questId}'"""));
        var item = Assert.Single((await ListAsync(parent)).EnumerateArray());
        Assert.Equal(5, item.GetProperty("stars").GetInt32());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("comment").ValueKind);
    }

    [Fact]
    public async Task Rate_TheSameRatingTwiceAtOnce_LeavesOneRow()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var both = await Task.WhenAll(RateAsync(parent, questId, 3), RateAsync(parent, questId, 3));

        Assert.All(both, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(1L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRatings" WHERE "QuestId" = '{questId}'"""));
    }

    [Fact]
    public async Task List_UnratedFirstThenNewestFinished()
    {
        var child = await _fixture.NewChildAsync();
        var oldRated = await FinishedQuestAsync(child);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var older = await FinishedQuestAsync(child);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var newer = await FinishedQuestAsync(child);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var newestRated = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, oldRated, 3)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, newestRated, 5)).StatusCode);

        var ids = (await ListAsync(parent)).EnumerateArray().Select(i => i.GetProperty("questId").GetGuid()).ToList();

        Assert.Equal([newer, older, newestRated, oldRated], ids);
    }

    [Fact]
    public async Task List_ProjectNotFinished_IsNotListed()
    {
        var child = await _fixture.NewChildAsync();
        await ApprovedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        Assert.Empty((await ListAsync(parent)).EnumerateArray());
    }

    [Fact]
    public async Task List_OnlyTheFamilysOwnProjectsAndComments()
    {
        var mine = await _fixture.NewChildAsync("Mine");
        var theirs = await _fixture.NewChildAsync("Theirs");
        var myQuest = await FinishedQuestAsync(mine);
        var theirQuest = await FinishedQuestAsync(theirs);
        var myParent = await ParentOfAsync(mine);
        var theirParent = await ParentOfAsync(theirs);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(theirParent, theirQuest, 1, "secret words")).StatusCode);

        var body = await ListAsync(myParent);

        Assert.Equal(myQuest, Assert.Single(body.EnumerateArray()).GetProperty("questId").GetGuid());
        Assert.DoesNotContain("secret words", body.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Rate_ProjectNotFinished_Returns409()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ApprovedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await RateAsync(parent, questId, 4);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("project_not_finished", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRatings" WHERE "QuestId" = '{questId}'"""));
    }

    [Fact]
    public async Task Rate_AnotherFamilysQuest_Returns404AndSavesNothing()
    {
        var owner = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(owner);
        var stranger = await _fixture.NewChildAsync();
        var otherParent = await ParentOfAsync(stranger);

        var response = await RateAsync(otherParent, questId, 5);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("quest_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRatings" WHERE "QuestId" = '{questId}'"""));
    }

    [Fact]
    public async Task Rate_UnknownQuest_Returns404()
    {
        var child = await _fixture.NewChildAsync();
        var parent = await ParentOfAsync(child);

        Assert.Equal(HttpStatusCode.NotFound, (await RateAsync(parent, Guid.NewGuid(), 4)).StatusCode);
    }

    [Fact]
    public async Task Endpoints_ChildSession_Return403AndSaveNothing()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);

        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.GetAsync("/parent/ratings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await RateAsync(child.Client, questId, 5)).StatusCode);
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRatings" WHERE "QuestId" = '{questId}'"""));
    }

    [Fact]
    public async Task Endpoints_KidModeOn_Return403()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);
        (await parent.PostAsync("/auth/kid-mode")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await parent.GetAsync("/parent/ratings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await RateAsync(parent, questId, 5)).StatusCode);
    }

    [Fact]
    public async Task Endpoints_NobodySignedIn_Return401()
    {
        var anonymous = _fixture.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/parent/ratings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RateAsync(anonymous, Guid.NewGuid(), 4)).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Rate_StarsOutOfRange_Returns400WithTheFieldCode(int stars)
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await RateAsync(parent, questId, stars);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal("stars_out_of_range", body.GetProperty("fieldCodes").GetProperty("stars").GetString());
        Assert.True(body.GetProperty("errors").TryGetProperty("stars", out _));
    }

    [Fact]
    public async Task Rate_MissingStars_Returns400()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await parent.PutAsync($"/quests/{questId}/rating", new { comment = "hm" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rate_CommentOver280_Returns400()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await RateAsync(parent, questId, 4, new string('a', 281));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("comment_too_long", (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty("comment").GetString());
    }

    [Theory]
    [InlineData("Email me at mum@example.com", "comment_contact_details")]
    [InlineData("Photos at https://example.com/x", "comment_contact_details")]
    [InlineData("see www.example.org", "comment_contact_details")]
    public async Task Rate_CommentWithEmailOrLink_Returns400AndSavesNothing(string comment, string code)
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await RateAsync(parent, questId, 4, comment);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty("comment").GetString());
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRatings" WHERE "QuestId" = '{questId}'"""));
    }

    [Fact]
    public async Task Rate_CommentWithABlockedTerm_Returns400()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);
        var blocked = QuestRuleData.LoadEmbedded().BlockedTerms.First();

        var response = await RateAsync(parent, questId, 4, $"Next time we want {blocked}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("comment_not_allowed", (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty("comment").GetString());
    }

    [Fact]
    public async Task Rate_CommentWithDigits_Returns204()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(child);
        var parent = await ParentOfAsync(child);

        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, questId, 4, "It took 3 sessions.")).StatusCode);
    }

    [Fact]
    public async Task Rate_ALibraryCopy_RatesTheOriginalAndNeverLogsTheComment()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var originalId = await ApprovedQuestAsync(owner);
        var taker = await _fixture.NewChildAsync("Taker");
        var copyId = await CopyAsync(taker, originalId);
        await FinishAsync(copyId);
        var parent = await ParentOfAsync(taker);

        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, copyId, 1, "distinctive-comment-text")).StatusCode);

        Assert.Equal(
            originalId,
            await _fixture.ScalarAsync<Guid>($"""SELECT "RatedQuestId" FROM quests."QuestRatings" WHERE "QuestId" = '{copyId}'"""));
        Assert.DoesNotContain(_fixture.Logs.Lines, m => m.Contains("distinctive-comment-text", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Library_ACopysLowRating_CountsForItsSourceAndHidesIt()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var originalId = await ApprovedQuestAsync(owner);
        var taker = await _fixture.NewChildAsync("Taker");
        var copyId = await CopyAsync(taker, originalId);
        await FinishAsync(copyId);
        var viewer = await _fixture.NewChildAsync("Viewer");
        Assert.Equal(originalId.ToString(), await MatchedLibraryIdAsync(viewer));

        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(await ParentOfAsync(taker), copyId, 1)).StatusCode);

        Assert.Null(await MatchedLibraryIdAsync(viewer));
    }

    [Fact]
    public async Task Library_AverageOfTwoOrLess_IsNeverOffered()
    {
        var owner = await _fixture.NewChildAsync();
        var questId = await FinishedQuestAsync(owner);
        var viewer = await _fixture.NewChildAsync();
        var parent = await ParentOfAsync(owner);

        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, questId, 2)).StatusCode);
        Assert.Null(await MatchedLibraryIdAsync(viewer));

        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(parent, questId, 3)).StatusCode);
        Assert.Equal(questId.ToString(), await MatchedLibraryIdAsync(viewer));
    }

    [Fact]
    public async Task Library_OrdersByAverageWithUnratedBetween_ThenHidesTheLow()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var ownerParent = await ParentOfAsync(owner);
        var taker = await _fixture.NewChildAsync("Taker");
        var takerParent = await ParentOfAsync(taker);

        // Created oldest to newest, so "newest first" alone would answer in the reverse order.
        var high = await FinishedQuestAsync(owner);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        var unrated = await ApprovedQuestAsync(owner);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        var middling = await FinishedQuestAsync(owner);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        var low = await FinishedQuestAsync(owner);
        // A second family's copy rates "middling" 3 and its owner 2: the pooled average is 2.5, still offered but below an
        // unrated Quest. The copy is taken first, because a Quest rated 2 on its own would already be hidden.
        var viewer = await _fixture.NewChildAsync("Viewer");
        var copy = await CopyAsync(taker, middling);
        await FinishAsync(copy);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(takerParent, copy, 3)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(ownerParent, high, 4)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(ownerParent, middling, 2)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(ownerParent, low, 2)).StatusCode);

        var offered = new List<string?>();
        for (var i = 0; i < 4; i++)
        {
            var next = await MatchedLibraryIdAsync(viewer);
            offered.Add(next);
            if (next is null)
            {
                break;
            }

            await RetireAsync(next);
        }

        Assert.Equal([high.ToString(), unrated.ToString(), middling.ToString(), null], offered);
    }

    [Fact]
    public async Task Library_InterestOverlapStillBeatsRating()
    {
        var owner = await _fixture.NewChildAsync();
        var ownerParent = await ParentOfAsync(owner);
        var wide = await FinishedQuestAsync(owner, ["football", "music"]);
        var narrow = await FinishedQuestAsync(owner, ["football"]);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(ownerParent, wide, 3)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await RateAsync(ownerParent, narrow, 5)).StatusCode);
        var viewer = await _fixture.NewChildAsync();

        Assert.Equal(wide.ToString(), await MatchedLibraryIdAsync(viewer, ["football", "music"]));
    }

    /// <summary>The taker takes a Draft copy of a library Quest, sends it and their parent approves it. Returns the copy's Quest id.</summary>
    private async Task<Guid> CopyAsync(QuestRequestApiFixture.ChildLogin taker, Guid libraryQuestId)
    {
        var response = await taker.Client.PostAsync(
            $"/quest-library/{libraryQuestId}/use",
            new { interests = _footballOnly, sessions = 6, minutesPerSession = 45 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var copyId = (await CookieClient.ReadAsync(response)).GetProperty("questId").GetGuid();
        return await SendAndApproveAsync(taker, copyId);
    }
}
