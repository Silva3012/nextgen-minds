using System.Net;
using System.Text.Json;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>S3.3 QA: schema v1 Quests, their library copies and blank stored questions all show the fixed per-pillar question everywhere.</summary>
public sealed class CoachQuestionFallbackQaTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private static readonly string[] Interests = ["football", "music"];

    private readonly QuestRequestApiFixture _fixture = fixture;

    public async Task InitializeAsync()
    {
        await _fixture.StartCleanAsync();
        await _fixture.ExecuteAsync("""UPDATE quests."Quests" SET "Status" = 'Rejected' WHERE "Status" = 'Approved'""");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<Guid> ReadyAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football", "music"]));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);
        Assert.Equal("Ready", done.GetProperty("status").GetString());
        return done.GetProperty("questId").GetGuid();
    }

    private async Task<CookieClient> ParentAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        return parent;
    }

    private async Task<Guid> ApprovedAsync(QuestRequestApiFixture.ChildLogin child, Guid questId)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);
        var parent = await ParentAsync(child);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);
        var assignment = await CookieClient.ReadAsync(await child.Client.GetAsync($"/assignments/by-quest/{questId}"));
        return assignment.GetProperty("assignmentId").GetGuid();
    }

    private static void AssertFallbacks(JsonElement missions)
    {
        var list = missions.EnumerateArray().ToList();
        Assert.NotEmpty(list);
        Assert.All(list, m => Assert.Equal(
            CoachFallback.For(Enum.Parse<Pillar>(m.GetProperty("pillar").GetString()!)),
            m.GetProperty("coachQuestion").GetString()));
    }

    [Fact]
    public async Task Review_SchemaV1Quest_ShowsTheFixedQuestionForEachPillar()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyAsync(child);
        await _fixture.MakeSchemaV1Async(questId);

        var quest = await CookieClient.ReadAsync(await child.Client.GetAsync($"/quests/{questId}"));

        AssertFallbacks(quest.GetProperty("missions"));
    }

    [Fact]
    public async Task LibraryCopyOfSchemaV1Quest_ShowsTheFixedQuestionInReviewApprovalsAndPlayer()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var libraryId = await ReadyAsync(owner);
        await _fixture.MakeSchemaV1Async(libraryId);
        await ApprovedAsync(owner, libraryId);
        var taker = await _fixture.NewChildAsync("Taker");

        var use = await taker.Client.PostAsync(
            $"/quest-library/{libraryId}/use",
            new { interests = Interests, sessions = 6, minutesPerSession = 45 });
        Assert.Equal(HttpStatusCode.Created, use.StatusCode);
        var copyId = (await CookieClient.ReadAsync(use)).GetProperty("questId").GetGuid();
        Assert.Equal(1, await _fixture.ScalarAsync<int>($"""SELECT "SchemaVersion" FROM quests."Quests" WHERE "Id" = '{copyId}'"""));

        AssertFallbacks((await CookieClient.ReadAsync(await taker.Client.GetAsync($"/quests/{copyId}"))).GetProperty("missions"));

        Assert.Equal(HttpStatusCode.NoContent, (await taker.Client.PostAsync($"/quests/{copyId}/send")).StatusCode);
        var parent = await ParentAsync(taker);
        var card = (await CookieClient.ReadAsync(await parent.GetAsync("/approvals"))).EnumerateArray().Single();
        AssertFallbacks(card.GetProperty("missions"));

        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{copyId}/approve")).StatusCode);
        var assignmentId = (await CookieClient.ReadAsync(await taker.Client.GetAsync($"/assignments/by-quest/{copyId}"))).GetProperty("assignmentId").GetGuid();
        AssertFallbacks((await CookieClient.ReadAsync(await taker.Client.GetAsync($"/assignments/{assignmentId}"))).GetProperty("missions"));
    }

    [Fact]
    public async Task BlankQuestionInStoredV2Content_FallsBackInReviewApprovalsAndPlayer()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyAsync(child);
        await _fixture.ExecuteAsync(
            """UPDATE quests."Quests" SET "Content" = jsonb_set(jsonb_set("Content", '{missions,0,coachQuestion}', '"   "'), '{missions,1,coachQuestion}', '""') WHERE "Id" = '"""
            + questId + "'");

        var review = await child.Client.GetAsync($"/quests/{questId}");
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        var reviewMissions = (await CookieClient.ReadAsync(review)).GetProperty("missions").EnumerateArray().ToList();
        Assert.Equal(CoachFallback.For(Enum.Parse<Pillar>(reviewMissions[0].GetProperty("pillar").GetString()!)), reviewMissions[0].GetProperty("coachQuestion").GetString());
        Assert.All(reviewMissions, m => Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("coachQuestion").GetString())));

        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);
        var parent = await ParentAsync(child);
        var card = (await CookieClient.ReadAsync(await parent.GetAsync("/approvals"))).EnumerateArray().Single();
        Assert.All(card.GetProperty("missions").EnumerateArray(), m => Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("coachQuestion").GetString())));
    }
}
