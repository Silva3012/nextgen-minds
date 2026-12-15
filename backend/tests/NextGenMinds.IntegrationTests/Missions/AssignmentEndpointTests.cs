using System.Net;
using System.Text.Json;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Portfolio;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Missions;

public sealed class AssignmentEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;

    // Earlier tests leave jobs behind; let them finish so they cannot touch this test's script.
    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>The child asks for a project, sends it, and a parent approves it. Returns the Quest id.</summary>
    private async Task<Guid> ApprovedQuestAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football", "music"]));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);
        var questId = done.GetProperty("questId").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);

        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);
        return questId;
    }

    private static async Task<Guid> AssignmentOfAsync(CookieClient client, Guid questId)
    {
        var response = await client.GetAsync($"/assignments/by-quest/{questId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await CookieClient.ReadAsync(response)).GetProperty("assignmentId").GetGuid();
    }

    private async Task<(Guid QuestId, Guid AssignmentId)> NewAssignmentAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var questId = await ApprovedQuestAsync(child);
        return (questId, await AssignmentOfAsync(child.Client, questId));
    }

    private static async Task<JsonElement> ViewAsync(CookieClient client, Guid assignmentId)
    {
        var response = await client.GetAsync($"/assignments/{assignmentId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await CookieClient.ReadAsync(response);
    }

    private static List<JsonElement> Missions(JsonElement view) => [.. view.GetProperty("missions").EnumerateArray()];

    private static string[] States(JsonElement view) =>
        [.. Missions(view).Select(m => m.GetProperty("state").GetString()!)];

    private static string[] Keys(JsonElement view) =>
        [.. Missions(view).Select(m => m.GetProperty("key").GetString()!)];

    /// <summary>Finishing needs evidence (S3.2), so these tests first give the mission a photo, unless it cannot have one.</summary>
    private async Task<HttpResponseMessage> CompleteAsync(CookieClient client, Guid assignmentId, string key)
    {
        await new EvidenceClient(_fixture).EnsureEvidenceAsync(client, assignmentId, key);
        return await client.PostAsync($"/assignments/{assignmentId}/missions/{key}/complete");
    }

    [Fact]
    public async Task Get_NewAssignment_ShowsEverythingThePlayerNeedsWithFirstMissionNow()
    {
        var child = await _fixture.NewChildAsync();
        var (questId, assignmentId) = await NewAssignmentAsync(child);

        var view = await ViewAsync(child.Client, assignmentId);

        Assert.Equal(assignmentId, view.GetProperty("assignmentId").GetGuid());
        Assert.Equal(questId, view.GetProperty("questId").GetGuid());
        Assert.False(string.IsNullOrWhiteSpace(view.GetProperty("title").GetString()));
        Assert.Equal(["Football", "Music"], view.GetProperty("interests").EnumerateArray().Select(i => i.GetString()));
        Assert.Equal("Active", view.GetProperty("status").GetString());
        var missions = Missions(view);
        Assert.Equal(Enumerable.Range(1, missions.Count), missions.Select(m => m.GetProperty("order").GetInt32()));
        Assert.Equal("Show", missions[^1].GetProperty("pillar").GetString());
        Assert.All(missions, m =>
        {
            Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("key").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("title").GetString()));
            Assert.NotEmpty(m.GetProperty("steps").EnumerateArray());
            Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("evidencePrompt").GetString()));
            Assert.True(m.GetProperty("minutes").GetInt32() > 0);
        });
        Assert.Equal("Now", States(view)[0]);
        Assert.All(States(view).Skip(1), s => Assert.Equal("Next", s));
    }

    [Fact]
    public async Task Get_SchemaV2Quest_ShowsItsOwnCoachQuestionOnEveryMission()
    {
        var child = await _fixture.NewChildAsync();
        var (questId, assignmentId) = await NewAssignmentAsync(child);

        var missions = Missions(await ViewAsync(child.Client, assignmentId));

        Assert.Equal(2, await _fixture.ScalarAsync<int>($"""SELECT "SchemaVersion" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        var questions = missions.Select(m => m.GetProperty("coachQuestion").GetString()!).ToList();
        Assert.All(questions, q => Assert.EndsWith("?", q, StringComparison.Ordinal));
        Assert.Equal(missions.Count, questions.Distinct().Count());
        var fallbacks = Enum.GetValues<Pillar>().Select(CoachFallback.For).ToHashSet();
        Assert.All(questions, q => Assert.DoesNotContain(q, fallbacks));
    }

    [Fact]
    public async Task Get_SchemaV1Quest_ShowsTheFixedQuestionForEachPillar()
    {
        var child = await _fixture.NewChildAsync();
        var (questId, assignmentId) = await NewAssignmentAsync(child);
        await _fixture.MakeSchemaV1Async(questId);

        var missions = Missions(await ViewAsync(child.Client, assignmentId));

        Assert.Equal(1, await _fixture.ScalarAsync<int>($"""SELECT "SchemaVersion" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        Assert.All(missions, m =>
        {
            var pillar = Enum.Parse<Pillar>(m.GetProperty("pillar").GetString()!);
            Assert.Equal(CoachFallback.For(pillar), m.GetProperty("coachQuestion").GetString());
        });
    }

    [Fact]
    public async Task Complete_NextMission_Returns204AndMovesTheNowMarkerOn()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);
        var keys = Keys(await ViewAsync(child.Client, assignmentId));

        var response = await CompleteAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var states = States(await ViewAsync(child.Client, assignmentId));
        Assert.Equal(["Done", "Now"], states.Take(2));
        Assert.All(states.Skip(2), s => Assert.Equal("Next", s));
    }

    [Fact]
    public async Task Complete_LaterMission_Returns409MissionLockedAndSavesNothing()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);
        var keys = Keys(await ViewAsync(child.Client, assignmentId));

        var response = await CompleteAsync(child.Client, assignmentId, keys[2]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("mission_locked", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal("Now", States(await ViewAsync(child.Client, assignmentId))[0]);
        Assert.Equal(0L, await ProgressCountAsync(assignmentId));
    }

    [Fact]
    public async Task Complete_UnknownMissionKey_Returns404MissionNotFound()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);

        var response = await CompleteAsync(child.Client, assignmentId, "no-such-mission");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("mission_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Complete_SameMissionTwice_IsIdempotentAndRecordsItOnce()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);
        var keys = Keys(await ViewAsync(child.Client, assignmentId));
        await CompleteAsync(child.Client, assignmentId, keys[0]);

        var again = await CompleteAsync(child.Client, assignmentId, keys[0]);

        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(1L, await ProgressCountAsync(assignmentId));
        Assert.Equal(["Done", "Now"], States(await ViewAsync(child.Client, assignmentId)).Take(2));
    }

    [Fact]
    public async Task Complete_SameMissionAtTheSameTime_BothSucceedAndItIsRecordedOnce()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);
        var keys = Keys(await ViewAsync(child.Client, assignmentId));

        await new EvidenceClient(_fixture).EnsureEvidenceAsync(child.Client, assignmentId, keys[0]); // once, before the race

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CompleteAsync(child.Client, assignmentId, keys[0])));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(1L, await ProgressCountAsync(assignmentId));
    }

    [Fact]
    public async Task Complete_EveryMissionInOrder_CompletesTheAssignmentOnTheLastOne()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);
        var keys = Keys(await ViewAsync(child.Client, assignmentId));

        foreach (var key in keys.Take(keys.Length - 1))
        {
            Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, key)).StatusCode);
        }

        Assert.Equal("Active", (await ViewAsync(child.Client, assignmentId)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, keys[^1])).StatusCode);

        var view = await ViewAsync(child.Client, assignmentId);
        Assert.Equal("Completed", view.GetProperty("status").GetString());
        Assert.All(States(view), s => Assert.Equal("Done", s));
        Assert.NotNull(await _fixture.ScalarAsync<string>($"""SELECT "CompletedAt"::text FROM missions."QuestAssignments" WHERE "Id" = '{assignmentId}'"""));
        // Finishing again after the end is still harmless.
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, keys[^1])).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await CompleteAsync(child.Client, assignmentId, keys[0])).StatusCode);
        Assert.Equal((long)keys.Length, await ProgressCountAsync(assignmentId));
    }

    [Fact]
    public async Task Current_NoAssignment_Returns204()
    {
        var child = await _fixture.NewChildAsync();

        var response = await child.Client.GetAsync("/assignments/current");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Current_ActiveAssignment_ReturnsItWithItsProgress()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);
        var keys = Keys(await ViewAsync(child.Client, assignmentId));
        await CompleteAsync(child.Client, assignmentId, keys[0]);

        var response = await child.Client.GetAsync("/assignments/current");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var view = await CookieClient.ReadAsync(response);
        Assert.Equal(assignmentId, view.GetProperty("assignmentId").GetGuid());
        Assert.Equal(["Done", "Now"], States(view).Take(2));
    }

    [Fact]
    public async Task Current_SeveralActive_PicksTheOneWorkedOnMostRecentlyElseTheNewest()
    {
        var child = await _fixture.NewChildAsync();
        var (_, older) = await NewAssignmentAsync(child);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var (_, newer) = await NewAssignmentAsync(child);

        // No progress anywhere: the newest assignment.
        Assert.Equal(newer, (await CookieClient.ReadAsync(await child.Client.GetAsync("/assignments/current"))).GetProperty("assignmentId").GetGuid());

        // Work on the older one: it wins now.
        _fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await CompleteAsync(child.Client, older, Keys(await ViewAsync(child.Client, older))[0]);
        Assert.Equal(older, (await CookieClient.ReadAsync(await child.Client.GetAsync("/assignments/current"))).GetProperty("assignmentId").GetGuid());

        // Work on the newer one later: back again.
        _fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await CompleteAsync(child.Client, newer, Keys(await ViewAsync(child.Client, newer))[0]);
        Assert.Equal(newer, (await CookieClient.ReadAsync(await child.Client.GetAsync("/assignments/current"))).GetProperty("assignmentId").GetGuid());
    }

    [Fact]
    public async Task Current_OnlyCompletedAssignment_Returns204()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await NewAssignmentAsync(child);
        foreach (var key in Keys(await ViewAsync(child.Client, assignmentId)))
        {
            await CompleteAsync(child.Client, assignmentId, key);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.GetAsync("/assignments/current")).StatusCode);
    }

    [Fact]
    public async Task Current_AnotherChildsAssignment_IsNotShown()
    {
        var first = await _fixture.NewChildAsync("Lwazi");
        var second = await _fixture.SiblingAsync(first, "Thandi");
        await NewAssignmentAsync(first);

        Assert.Equal(HttpStatusCode.NoContent, (await second.Client.GetAsync("/assignments/current")).StatusCode);
    }

    [Fact]
    public async Task ByQuest_QuestWithoutAssignment_Returns404()
    {
        var child = await _fixture.NewChildAsync();

        var response = await child.Client.GetAsync($"/assignments/by-quest/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("assignment_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Endpoints_AnotherChildInTheFamily_Return404()
    {
        var owner = await _fixture.NewChildAsync("Lwazi");
        var sibling = await _fixture.SiblingAsync(owner, "Thandi");
        var (questId, assignmentId) = await NewAssignmentAsync(owner);
        var key = Keys(await ViewAsync(owner.Client, assignmentId))[0];

        Assert.Equal(HttpStatusCode.NotFound, (await sibling.Client.GetAsync($"/assignments/{assignmentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sibling.Client.GetAsync($"/assignments/by-quest/{questId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CompleteAsync(sibling.Client, assignmentId, key)).StatusCode);
        Assert.Equal(0L, await ProgressCountAsync(assignmentId));
    }

    [Fact]
    public async Task Endpoints_AnotherFamily_Return404()
    {
        var owner = await _fixture.NewChildAsync("Lwazi");
        var stranger = await _fixture.NewChildAsync("Lerato");
        var (questId, assignmentId) = await NewAssignmentAsync(owner);
        var key = Keys(await ViewAsync(owner.Client, assignmentId))[0];

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Client.GetAsync($"/assignments/{assignmentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Client.GetAsync($"/assignments/by-quest/{questId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CompleteAsync(stranger.Client, assignmentId, key)).StatusCode);
        Assert.Equal(0L, await ProgressCountAsync(assignmentId));
    }

    [Fact]
    public async Task Endpoints_AdultWithoutChildSession_Return401()
    {
        var child = await _fixture.NewChildAsync();
        var (questId, assignmentId) = await NewAssignmentAsync(child);
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.GetAsync("/assignments/current")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.GetAsync($"/assignments/{assignmentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.GetAsync($"/assignments/by-quest/{questId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CompleteAsync(parent, assignmentId, "any")).StatusCode);
    }

    [Fact]
    public async Task Endpoints_NotSignedIn_Return401()
    {
        var anonymous = _fixture.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/assignments/current")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/assignments/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CompleteAsync(anonymous, Guid.NewGuid(), "any")).StatusCode);
    }

    private Task<long> ProgressCountAsync(Guid assignmentId) =>
        _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM missions."MissionProgress" WHERE "AssignmentId" = '{assignmentId}'""");
}
