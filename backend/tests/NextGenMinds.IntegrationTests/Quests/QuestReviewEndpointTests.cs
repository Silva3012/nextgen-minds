using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

public sealed class QuestReviewEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;

    // Earlier tests leave jobs behind; let them finish so they cannot touch this test's script.
    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<Guid> RequestAsync(CookieClient client, object? body = null)
    {
        var response = await client.PostAsync("/quest-requests", body ?? QuestRequestApiFixture.ValidBody(["football", "music"]));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> ReadyQuestAsync(CookieClient client, object? body = null)
    {
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(client, await RequestAsync(client, body));
        Assert.Equal("Ready", done.GetProperty("status").GetString());
        return done.GetProperty("questId").GetGuid();
    }

    private Task<string?> QuestStatusAsync(Guid questId) =>
        _fixture.ScalarAsync<string>($"""SELECT "Status" FROM quests."Quests" WHERE "Id" = '{questId}'""");

    [Fact]
    public async Task Get_OwnQuest_Returns200WithEverythingTheProjectPageShows()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client, QuestRequestApiFixture.ValidBody(["football", "music"], "how ants find sugar", 6, 45));

        var response = await child.Client.GetAsync($"/quests/{questId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quest = await CookieClient.ReadAsync(response);
        Assert.Equal(questId, quest.GetProperty("id").GetGuid());
        Assert.Equal("Draft", quest.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(quest.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(quest.GetProperty("drivingQuestion").GetString()));
        Assert.Equal(["Football", "Music"], quest.GetProperty("interests").EnumerateArray().Select(i => i.GetString()));
        Assert.True(quest.GetProperty("hasNoticedText").GetBoolean());
        Assert.DoesNotContain("ants", quest.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(6, quest.GetProperty("sessions").GetInt32());
        Assert.Equal(45, quest.GetProperty("minutesPerSession").GetInt32());
        var missions = quest.GetProperty("missions").EnumerateArray().ToList();
        Assert.Equal(Enumerable.Range(1, missions.Count), missions.Select(m => m.GetProperty("order").GetInt32()));
        Assert.Equal("Show", missions[^1].GetProperty("pillar").GetString());
        foreach (var pillar in new[] { "Create", "Discover", "Engineer", "Build" })
        {
            Assert.Contains(missions, m => m.GetProperty("pillar").GetString() == pillar);
        }

        Assert.All(missions, m =>
        {
            Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("key").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("title").GetString()));
            Assert.True(m.GetProperty("minutes").GetInt32() > 0);
            Assert.EndsWith("?", m.GetProperty("coachQuestion").GetString(), StringComparison.Ordinal);
        });
        Assert.False(string.IsNullOrWhiteSpace(quest.GetProperty("show").GetProperty("title").GetString()));
        Assert.NotEmpty(quest.GetProperty("materials").EnumerateArray());
        Assert.True(quest.GetProperty("estimatedTotalCostZar").GetDecimal() >= 0);
        Assert.NotEmpty(quest.GetProperty("adultSteps").EnumerateArray());
        Assert.NotEmpty(quest.GetProperty("safetyNotes").EnumerateArray());
    }

    [Fact]
    public async Task Get_QuestMadeWithoutFreeText_HasNoNoticedTextFlag()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);

        var quest = await CookieClient.ReadAsync(await child.Client.GetAsync($"/quests/{questId}"));

        Assert.False(quest.GetProperty("hasNoticedText").GetBoolean());
    }

    [Fact]
    public async Task Get_StoredContent_ParsesAndPassesEveryValidationRule()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);
        var json = await _fixture.ScalarAsync<string>($"""SELECT "Content"::text FROM quests."Quests" WHERE "Id" = '{questId}'""");
        var validator = _fixture.Services.GetRequiredService<IQuestValidator>();

        var result = validator.Validate(json!);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Get_AnotherChildsQuestInTheSameFamilyOrAnotherFamily_Returns404()
    {
        var owner = await _fixture.NewChildAsync();
        var sibling = await _fixture.SiblingAsync(owner, "Thandi");
        var stranger = await _fixture.NewChildAsync("Lerato");
        var questId = await ReadyQuestAsync(owner.Client);

        var siblingResponse = await sibling.Client.GetAsync($"/quests/{questId}");
        var strangerResponse = await stranger.Client.GetAsync($"/quests/{questId}");

        Assert.Equal(HttpStatusCode.NotFound, siblingResponse.StatusCode);
        Assert.Equal("quest_not_found", (await CookieClient.ReadAsync(siblingResponse)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.NotFound, strangerResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.GetAsync($"/quests/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task AnotherChild_CannotSendOrReplaceAQuest()
    {
        var owner = await _fixture.NewChildAsync();
        var sibling = await _fixture.SiblingAsync(owner, "Thandi");
        var questId = await ReadyQuestAsync(owner.Client);

        Assert.Equal(HttpStatusCode.NotFound, (await sibling.Client.PostAsync($"/quests/{questId}/send")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sibling.Client.PostAsync($"/quests/{questId}/regenerate")).StatusCode);

        Assert.Equal("Draft", await QuestStatusAsync(questId));
    }

    [Fact]
    public async Task Endpoints_AdultWithNoChildLoggedIn_Return401()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);
        var (parent, _, _) = await _fixture.SignUpParentAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.GetAsync($"/quests/{questId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.PostAsync($"/quests/{questId}/send")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.PostAsync($"/quests/{questId}/regenerate")).StatusCode);
        Assert.Equal("Draft", await QuestStatusAsync(questId));
    }

    [Fact]
    public async Task Send_DraftQuest_Returns204AndMovesItToAwaitingApproval()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);

        var response = await child.Client.PostAsync($"/quests/{questId}/send");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("AwaitingApproval", await QuestStatusAsync(questId));
        var quest = await CookieClient.ReadAsync(await child.Client.GetAsync($"/quests/{questId}"));
        Assert.Equal("AwaitingApproval", quest.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Send_SecondTime_Returns409QuestNotDraft()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);
        await child.Client.PostAsync($"/quests/{questId}/send");

        var response = await child.Client.PostAsync($"/quests/{questId}/send");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("quest_not_draft", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal("AwaitingApproval", await QuestStatusAsync(questId));
    }

    [Fact]
    public async Task Send_TwoTapsAtOnce_OnlyOneSucceeds()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => child.Client.PostAsync($"/quests/{questId}/send")));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Regenerate_DraftQuest_Returns202QueuesTheSameInputsAndReplacesTheOldQuestThenTheNewOneIsReady()
    {
        var child = await _fixture.NewChildAsync();
        var oldQuestId = await ReadyQuestAsync(child.Client, QuestRequestApiFixture.ValidBody(["football", "music"], "how ants find sugar", 5, 30));
        _fixture.Generator.Seen.Clear();

        var response = await child.Client.PostAsync($"/quests/{oldQuestId}/regenerate");

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var newRequestId = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        Assert.EndsWith($"/quest-requests/{newRequestId}", response.Headers.Location?.ToString(), StringComparison.Ordinal);
        Assert.Equal("Replaced", await QuestStatusAsync(oldQuestId));
        Assert.Equal(["football", "music"], (await _fixture.ScalarAsync<string[]>($"""SELECT "Interests" FROM quests."QuestRequests" WHERE "Id" = '{newRequestId}'"""))!);
        Assert.Equal("how ants find sugar", await _fixture.ScalarAsync<string>($"""SELECT "NoticedText" FROM quests."QuestRequests" WHERE "Id" = '{newRequestId}'"""));
        Assert.Equal(5, await _fixture.ScalarAsync<int>($"""SELECT "Sessions" FROM quests."QuestRequests" WHERE "Id" = '{newRequestId}'"""));
        Assert.Equal(30, await _fixture.ScalarAsync<int>($"""SELECT "MinutesPerSession" FROM quests."QuestRequests" WHERE "Id" = '{newRequestId}'"""));

        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, newRequestId);
        Assert.Equal("Ready", done.GetProperty("status").GetString());
        var newQuestId = done.GetProperty("questId").GetGuid();
        Assert.NotEqual(oldQuestId, newQuestId);
        Assert.Equal("Draft", await QuestStatusAsync(newQuestId));
        var seen = Assert.Single(_fixture.Generator.Seen);
        Assert.Equal(5, seen.Sessions);
        Assert.Equal(30, seen.MinutesPerSession);
    }

    [Fact]
    public async Task Regenerate_NotDraft_Returns409AndStartsNothing()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);
        await child.Client.PostAsync($"/quests/{questId}/send");
        var before = await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'""");

        var response = await child.Client.PostAsync($"/quests/{questId}/regenerate");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("quest_not_draft", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(before, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'"""));
        Assert.Equal("AwaitingApproval", await QuestStatusAsync(questId));
    }

    [Fact]
    public async Task Send_ReplacedQuest_Returns409()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);
        await child.Client.PostAsync($"/quests/{questId}/regenerate");

        var response = await child.Client.PostAsync($"/quests/{questId}/send");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Replaced", await QuestStatusAsync(questId));
    }

    [Fact]
    public async Task Regenerate_TwoTapsAtOnce_ReplacesOnceAndStartsOneRequest()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);

        var responses = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => child.Client.PostAsync($"/quests/{questId}/regenerate")));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Accepted));
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(2L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'"""));
    }

    [Fact]
    public async Task Regenerate_DailyLimitUsedUp_Returns429AndTheOldQuestStaysDraft()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await ReadyQuestAsync(child.Client);
        for (var i = 0; i < 4; i++)
        {
            await RequestAsync(child.Client);
        }

        var response = await child.Client.PostAsync($"/quests/{questId}/regenerate");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("daily_limit_reached", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal("Draft", await QuestStatusAsync(questId));
        Assert.Equal(5L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'"""));
    }

    [Fact]
    public async Task QuestRequestStatus_WhenReady_StillReturnsTheQuestId()
    {
        var child = await _fixture.NewChildAsync();
        var requestId = await RequestAsync(child.Client);

        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, requestId);

        var questId = done.GetProperty("questId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await child.Client.GetAsync($"/quests/{questId}")).StatusCode);
    }
}
