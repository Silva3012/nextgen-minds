using System.Net;
using System.Text.Json;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Portfolio;

public sealed class ProgressEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private sealed record Mission(string Key, string Pillar);

    private static async Task<List<Mission>> MissionsAsync(CookieClient client, Guid assignmentId)
    {
        var response = await client.GetAsync($"/assignments/{assignmentId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await CookieClient.ReadAsync(response)).GetProperty("missions").EnumerateArray()
            .Select(m => new Mission(m.GetProperty("key").GetString()!, m.GetProperty("pillar").GetString()!))];
    }

    /// <summary>Adds a photo and finishes the next mission, as the child does.</summary>
    private async Task FinishAsync(QuestRequestApiFixture.ChildLogin child, Guid assignmentId, string key)
    {
        await _evidence.AddAsync(child.Client, assignmentId, key);
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/assignments/{assignmentId}/missions/{key}/complete")).StatusCode);
    }

    private async Task<CookieClient> ParentOfAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        return parent;
    }

    private static Task<HttpResponseMessage> ConfirmAsync(CookieClient parent, Guid assignmentId, string key) =>
        parent.PostAsync("/parent/check-work/confirm", new { assignmentId, missionKey = key });

    private static async Task<JsonElement> ReadOkAsync(CookieClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await CookieClient.ReadAsync(response);
    }

    private static JsonElement PillarOf(JsonElement progress, string pillar) =>
        progress.GetProperty("pillars").EnumerateArray().Single(p => p.GetProperty("pillar").GetString() == pillar);

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await CookieClient.ReadAsync(response)).GetProperty("code").GetString();

    // ---- levels ----

    [Fact]
    public async Task MyProgress_NothingConfirmed_ListsAllFourPillarsAtSparkAndNoBadges()
    {
        var child = await _fixture.NewChildAsync();

        var progress = await ReadOkAsync(child.Client, "/me/progress");

        Assert.Equal(["Create", "Discover", "Engineer", "Build"], progress.GetProperty("pillars").EnumerateArray().Select(p => p.GetProperty("pillar").GetString()));
        Assert.All(progress.GetProperty("pillars").EnumerateArray(), p =>
        {
            Assert.Equal("Spark", p.GetProperty("level").GetString());
            Assert.Equal(0, p.GetProperty("confirmedCount").GetInt32());
            Assert.Equal(2, p.GetProperty("nextLevelAt").GetInt32());
        });
        Assert.Equal(0, progress.GetProperty("badges").GetArrayLength());
    }

    [Fact]
    public async Task Confirm_FinishedMission_RaisesTheCountAndIsListedNoMore()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var missions = await MissionsAsync(child.Client, assignmentId);
        await FinishAsync(child, assignmentId, missions[0].Key);
        var parent = await ParentOfAsync(child);
        Assert.Equal(1, (await ReadOkAsync(parent, "/parent/check-work")).GetArrayLength());

        var confirmed = await ConfirmAsync(parent, assignmentId, missions[0].Key);

        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
        var progress = await ReadOkAsync(child.Client, "/me/progress");
        Assert.Equal(1, PillarOf(progress, missions[0].Pillar).GetProperty("confirmedCount").GetInt32());
        Assert.Equal(0, (await ReadOkAsync(parent, "/parent/check-work")).GetArrayLength());
        Assert.Equal(0, (await ReadOkAsync(parent, "/parent/check-work/count")).GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task Confirm_TwiceInARow_LeavesOneRow()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var missions = await MissionsAsync(child.Client, assignmentId);
        await FinishAsync(child, assignmentId, missions[0].Key);
        var parent = await ParentOfAsync(child);

        var both = await Task.WhenAll(ConfirmAsync(parent, assignmentId, missions[0].Key), ConfirmAsync(parent, assignmentId, missions[0].Key));
        var again = await ConfirmAsync(parent, assignmentId, missions[0].Key);

        Assert.All(both, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(1, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM portfolio."MissionConfirmations" WHERE "AssignmentId" = '{assignmentId}'"""));
    }

    [Fact]
    public async Task Confirm_MissionNotFinished_ConflictsWithMissionNotFinished()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var missions = await MissionsAsync(child.Client, assignmentId);
        await _evidence.AddAsync(child.Client, assignmentId, missions[0].Key); // evidence but not finished
        var parent = await ParentOfAsync(child);

        var response = await ConfirmAsync(parent, assignmentId, missions[0].Key);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("mission_not_finished", await CodeAsync(response));
    }

    [Fact]
    public async Task Confirm_ShowMission_ConflictsWithNotAPillarMission()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var missions = await MissionsAsync(child.Client, assignmentId);
        foreach (var mission in missions)
        {
            await FinishAsync(child, assignmentId, mission.Key);
        }

        var parent = await ParentOfAsync(child);
        var show = missions.Single(m => m.Pillar == "Show");

        var response = await ConfirmAsync(parent, assignmentId, show.Key);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("not_a_pillar_mission", await CodeAsync(response));
        Assert.DoesNotContain(
            (await ReadOkAsync(parent, "/parent/check-work")).EnumerateArray(),
            item => item.GetProperty("pillar").GetString() == "Show");
    }

    [Fact]
    public async Task Confirm_AnotherFamilysMissionOrUnknownKey_IsNotFound()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var missions = await MissionsAsync(child.Client, assignmentId);
        await FinishAsync(child, assignmentId, missions[0].Key);
        var stranger = await ParentOfAsync(await _fixture.NewChildAsync("Lerato"));
        var parent = await ParentOfAsync(child);

        var other = await ConfirmAsync(stranger, assignmentId, missions[0].Key);
        var unknown = await ConfirmAsync(parent, assignmentId, "no-such-mission");
        var noAssignment = await ConfirmAsync(parent, Guid.NewGuid(), missions[0].Key);

        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);
        Assert.Equal("mission_not_found", await CodeAsync(other));
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, noAssignment.StatusCode);
        Assert.Equal(0, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM portfolio."MissionConfirmations" WHERE "AssignmentId" = '{assignmentId}'"""));
    }

    // ---- who may call what ----

    [Fact]
    public async Task Endpoints_WrongActor_AreRefused()
    {
        var child = await _fixture.NewChildAsync();
        var parent = await ParentOfAsync(child);

        // A child session on the browser: the adult-only endpoints say 403.
        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.GetAsync("/parent/check-work")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.GetAsync("/parent/check-work/count")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.PostAsync("/parent/check-work/confirm", new { assignmentId = Guid.NewGuid(), missionKey = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.GetAsync($"/parent/children/{child.ChildId}/progress")).StatusCode);

        // An adult without a child session cannot read /me/progress.
        Assert.True((await parent.GetAsync("/me/progress")).StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);

        // Nobody signed in.
        using var anonymous = _fixture.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/parent/check-work")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/me/progress")).StatusCode);
    }

    // ---- check work list ----

    [Fact]
    public async Task CheckWork_FinishedMissions_ListsUnconfirmedNewestFirstWithWorkingReadLinks()
    {
        var child = await _fixture.NewChildAsync("Sipho");
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var missions = await MissionsAsync(child.Client, assignmentId);
        await FinishAsync(child, assignmentId, missions[0].Key);
        await FinishAsync(child, assignmentId, missions[1].Key);
        await child.Client.PutAsync($"/assignments/{assignmentId}/missions/{missions[1].Key}/reflection", new { text = "The ball curved." });
        var parent = await ParentOfAsync(child);
        Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(parent, assignmentId, missions[0].Key)).StatusCode);

        var list = await ReadOkAsync(parent, "/parent/check-work");

        var item = Assert.Single(list.EnumerateArray());
        Assert.Equal(missions[1].Key, item.GetProperty("missionKey").GetString());
        Assert.Equal(child.ChildId, item.GetProperty("childId").GetGuid());
        Assert.Equal("Sipho", item.GetProperty("childName").GetString());
        Assert.False(string.IsNullOrEmpty(item.GetProperty("avatar").GetString()));
        Assert.Equal(assignmentId, item.GetProperty("assignmentId").GetGuid());
        Assert.Equal(missions[1].Pillar, item.GetProperty("pillar").GetString());
        Assert.False(string.IsNullOrEmpty(item.GetProperty("questTitle").GetString()));
        Assert.False(string.IsNullOrEmpty(item.GetProperty("missionTitle").GetString()));
        Assert.Equal("The ball curved.", item.GetProperty("reflection").GetString());
        var photo = Assert.Single(item.GetProperty("evidence").EnumerateArray());
        Assert.Equal("Photo", photo.GetProperty("kind").GetString());
        using var http = new HttpClient();
        Assert.True((await http.GetByteArrayAsync(photo.GetProperty("url").GetString())).Length > 0);
        Assert.Equal(1, (await ReadOkAsync(parent, "/parent/check-work/count")).GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task CheckWork_OtherFamily_SeesNothingOfThisOne()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        await FinishAsync(child, assignmentId, (await MissionsAsync(child.Client, assignmentId))[0].Key);
        var stranger = await ParentOfAsync(await _fixture.NewChildAsync("Lerato"));

        Assert.Equal(0, (await ReadOkAsync(stranger, "/parent/check-work")).GetArrayLength());
        Assert.Equal(0, (await ReadOkAsync(stranger, "/parent/check-work/count")).GetProperty("count").GetInt32());
    }

    // ---- badges ----

    [Fact]
    public async Task Progress_FirstMissionFinished_EarnsFirstMissionBadgeWithoutConfirmation()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        await FinishAsync(child, assignmentId, (await MissionsAsync(child.Client, assignmentId))[0].Key);

        var progress = await ReadOkAsync(child.Client, "/me/progress");

        var badge = Assert.Single(progress.GetProperty("badges").EnumerateArray());
        Assert.Equal("first-mission", badge.GetProperty("key").GetString());
        Assert.Equal("First mission", badge.GetProperty("title").GetString());
        Assert.All(progress.GetProperty("pillars").EnumerateArray(), p => Assert.Equal(0, p.GetProperty("confirmedCount").GetInt32()));
    }

    [Fact]
    public async Task Progress_WholeQuestFinishedAndConfirmed_EarnsQuestStampAndLevels()
    {
        var child = await _fixture.NewChildAsync("Sipho");
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var missions = await MissionsAsync(child.Client, assignmentId);
        foreach (var mission in missions)
        {
            await FinishAsync(child, assignmentId, mission.Key);
        }

        var parent = await ParentOfAsync(child);
        var waiting = (await ReadOkAsync(parent, "/parent/check-work")).EnumerateArray().ToList();
        Assert.Equal(missions.Count(m => m.Pillar != "Show"), waiting.Count);
        foreach (var item in waiting)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await ConfirmAsync(parent, assignmentId, item.GetProperty("missionKey").GetString()!)).StatusCode);
        }

        var progress = await ReadOkAsync(child.Client, "/me/progress");
        var keys = progress.GetProperty("badges").EnumerateArray().Select(b => b.GetProperty("key").GetString()!).ToList();
        Assert.Contains("first-mission", keys);
        var stamp = progress.GetProperty("badges").EnumerateArray().Single(b => b.GetProperty("key").GetString()!.StartsWith("quest-stamp-", StringComparison.Ordinal));
        Assert.Equal("Quest stamp", stamp.GetProperty("title").GetString());
        Assert.False(string.IsNullOrEmpty(stamp.GetProperty("questTitle").GetString()));
        Assert.All(progress.GetProperty("pillars").EnumerateArray(), p => Assert.True(p.GetProperty("confirmedCount").GetInt32() >= 1));
        var practised = progress.GetProperty("pillars").EnumerateArray()
            .Where(p => p.GetProperty("confirmedCount").GetInt32() >= 2)
            .Select(p => $"pillar-practise-{p.GetProperty("pillar").GetString()!.ToLowerInvariant()}");
        Assert.Equal(practised.Order(), keys.Where(k => k.StartsWith("pillar-practise-", StringComparison.Ordinal)).Order());
    }

    // ---- the parent's view of a child ----

    [Fact]
    public async Task ParentChildProgress_OwnChildSucceedsAndOtherFamilysChildIsNotFound()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var key = (await MissionsAsync(child.Client, assignmentId))[0].Key;
        await FinishAsync(child, assignmentId, key);
        var parent = await ParentOfAsync(child);
        await ConfirmAsync(parent, assignmentId, key);
        var stranger = await ParentOfAsync(await _fixture.NewChildAsync("Lerato"));

        var own = await ReadOkAsync(parent, $"/parent/children/{child.ChildId}/progress");
        var other = await stranger.GetAsync($"/parent/children/{child.ChildId}/progress");

        Assert.Equal(4, own.GetProperty("pillars").GetArrayLength());
        Assert.Equal(1, own.GetProperty("pillars").EnumerateArray().Sum(p => p.GetProperty("confirmedCount").GetInt32()));
        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);
        Assert.Equal("child_not_found", await CodeAsync(other));
    }

    [Fact]
    public async Task MyProgress_Sibling_NeverSeesTheOtherChildsProgress()
    {
        var first = await _fixture.NewChildAsync("Lwazi");
        var second = await _fixture.SiblingAsync(first, "Thandi");
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(first);
        await FinishAsync(first, assignmentId, (await MissionsAsync(first.Client, assignmentId))[0].Key);

        var progress = await ReadOkAsync(second.Client, "/me/progress");

        Assert.Equal(0, progress.GetProperty("badges").GetArrayLength());
    }
}
