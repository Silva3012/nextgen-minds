using System.Net;
using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

public sealed class QuestRequestEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;

    // Earlier tests leave jobs behind (the limit tests queue several); let them finish so they cannot touch this test's script.
    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<Guid> PostAsync(CookieClient client, object body)
    {
        var response = await client.PostAsync("/quest-requests", body);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Post_ValidRequest_Returns202ThenMovesThroughGeneratingToReadyWithAStoredDraftQuest()
    {
        var child = await _fixture.NewChildAsync();
        var gate = new TaskCompletionSource();
        _fixture.Generator.Behavior = async request =>
        {
            await gate.Task;
            return await _fixture.Generator.Default(request);
        };

        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football", "music"], "how ants find sugar"));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        Assert.EndsWith($"/quest-requests/{id}", response.Headers.Location?.ToString(), StringComparison.Ordinal);

        // While the generator waits, the worker has marked the request Generating (or is about to).
        JsonElement waiting;
        var deadline = DateTime.UtcNow.AddSeconds(30);
        do
        {
            Assert.True(DateTime.UtcNow < deadline, "The worker never picked up the request.");
            await Task.Delay(25);
            waiting = await CookieClient.ReadAsync(await child.Client.GetAsync($"/quest-requests/{id}"));
        }
        while (waiting.GetProperty("status").GetString() == "Queued");
        Assert.Equal("Generating", waiting.GetProperty("status").GetString());
        Assert.Null(waiting.GetProperty("questId").GetString());

        gate.SetResult();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        Assert.Equal("Ready", done.GetProperty("status").GetString());
        Assert.Null(done.GetProperty("failureMessage").GetString());
        var questId = done.GetProperty("questId").GetGuid();
        Assert.Equal("Draft", await _fixture.ScalarAsync<string>($"""SELECT "Status" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        Assert.Equal(questId, await _fixture.ScalarAsync<Guid>($"""SELECT "QuestId" FROM quests."QuestRequests" WHERE "Id" = '{id}'"""));
    }

    [Fact]
    public async Task Post_OnlyInterests_UsesTheScreenDefaultsOfSixSessionsOfFortyFiveMinutes()
    {
        var child = await _fixture.NewChildAsync();

        var id = await PostAsync(child.Client, new { interests = (string[])["music"] });

        Assert.Equal(6, await _fixture.ScalarAsync<int>($"""SELECT "Sessions" FROM quests."QuestRequests" WHERE "Id" = '{id}'"""));
        Assert.Equal(45, await _fixture.ScalarAsync<int>($"""SELECT "MinutesPerSession" FROM quests."QuestRequests" WHERE "Id" = '{id}'"""));
    }

    [Fact]
    public async Task Post_Ready_StoresTheWholeQuestAsJsonWithItsSchemaVersionAndOwner()
    {
        var child = await _fixture.NewChildAsync();

        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody(["football", "music"], "how ants find sugar", sessions: 5, minutes: 30));
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        Assert.Equal("Ready", done.GetProperty("status").GetString());
        var questId = done.GetProperty("questId").GetGuid();
        Assert.Equal(1, await _fixture.ScalarAsync<int>($"""SELECT "SchemaVersion" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        Assert.Equal(child.ChildId, await _fixture.ScalarAsync<Guid>($"""SELECT "ChildId" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        Assert.Equal(id, await _fixture.ScalarAsync<Guid>($"""SELECT "QuestRequestId" FROM quests."Quests" WHERE "Id" = '{questId}'"""));
        var json = await _fixture.ScalarAsync<string>($"""SELECT "Content"::text FROM quests."Quests" WHERE "Id" = '{questId}'""");
        var parsed = new QuestParser().Parse(json!);
        Assert.True(parsed.IsSuccess);
        Assert.Equal(5, parsed.Value.Sessions);
        Assert.Equal(30, parsed.Value.MinutesPerSession);
        Assert.Equal(["Football", "Music", "how ants find sugar"], parsed.Value.Interests);
    }

    [Fact]
    public async Task Post_WithNoticedText_RecordsThatFreeTextWasUsedAndPicksOnlyDoNot()
    {
        var child = await _fixture.NewChildAsync();

        var withText = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody(["music"], "  the way birds line up  "));
        var withoutText = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody(["music"]));

        Assert.True(await _fixture.ScalarAsync<bool>($"""SELECT "UsedFreeText" FROM quests."QuestRequests" WHERE "Id" = '{withText}'"""));
        Assert.Equal("the way birds line up", await _fixture.ScalarAsync<string>($"""SELECT "NoticedText" FROM quests."QuestRequests" WHERE "Id" = '{withText}'"""));
        Assert.False(await _fixture.ScalarAsync<bool>($"""SELECT "UsedFreeText" FROM quests."QuestRequests" WHERE "Id" = '{withoutText}'"""));
    }

    [Fact]
    public async Task Post_Ready_SendsTheModelDisplayWordsAndNothingAboutTheChild()
    {
        var child = await _fixture.NewChildAsync("Zanele");

        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody(["space"], "why the moon follows the car"));
        await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        var seen = Assert.Single(_fixture.Generator.Seen);
        Assert.Equal(["Space", "why the moon follows the car"], seen.Interests);
        var everything = JsonSerializer.Serialize(seen);
        Assert.DoesNotContain("Zanele", everything, StringComparison.Ordinal);
        Assert.DoesNotContain(child.ChildId.ToString(), everything, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Post_PipelineFails_EndsFailedWithAFriendlySentenceAndStoresTheCodeOnly()
    {
        var child = await _fixture.NewChildAsync();
        _fixture.Generator.Behavior = _ => Task.FromResult(ScriptedQuestGenerator.ProviderTimeout());

        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        Assert.Equal("Failed", done.GetProperty("status").GetString());
        Assert.Null(done.GetProperty("questId").GetString());
        var message = done.GetProperty("failureMessage").GetString();
        Assert.Equal(QuestRequestService.FailureMessage, message);
        Assert.DoesNotContain("provider", message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(
            QuestGenerationErrorCodes.ProviderFailed,
            await _fixture.ScalarAsync<string>($"""SELECT "FailureCode" FROM quests."QuestRequests" WHERE "Id" = '{id}'"""));
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "QuestRequestId" = '{id}'"""));
    }

    [Fact]
    public async Task Post_PipelineFails_TheWorkerDoesNotRetryOnTopOfThePipelinesOwnAttempts()
    {
        var child = await _fixture.NewChildAsync();
        _fixture.Generator.Behavior = _ => Task.FromResult(ScriptedQuestGenerator.ProviderTimeout());

        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        Assert.Equal(QuestGenerationPipeline.MaxAttempts, _fixture.Generator.Seen.Count);
    }

    [Fact]
    public async Task Post_AfterAFailedJob_TheWorkerStillMakesTheNextQuest()
    {
        var child = await _fixture.NewChildAsync();
        _fixture.Generator.Behavior = _ => throw new InvalidOperationException("boom");
        var crashed = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        var crashedDone = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, crashed);
        _fixture.Generator.Reset();

        var next = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        var nextDone = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, next);

        Assert.Equal("Failed", crashedDone.GetProperty("status").GetString());
        Assert.Equal(
            QuestRequestErrorCodes.Unexpected,
            await _fixture.ScalarAsync<string>($"""SELECT "FailureCode" FROM quests."QuestRequests" WHERE "Id" = '{crashed}'"""));
        Assert.Equal("Ready", nextDone.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Post_NoticedTextWithABlockedWord_Returns400WithFieldCodeAndQueuesNothing()
    {
        var child = await _fixture.NewChildAsync();
        var blocked = QuestFixtures().BlockedTerms.First();

        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football"], $"I want to play with {blocked}"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal("noticed_not_allowed", body.GetProperty("fieldCodes").GetProperty("noticed").GetString());
        Assert.True(body.GetProperty("errors").TryGetProperty("noticed", out _));
        Assert.Empty(_fixture.Generator.Seen);
        Assert.Equal(0L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'"""));
    }

    [Theory]
    [InlineData("[]", null, "interests", "interests_required")]
    [InlineData("[\"football\",\"music\",\"space\",\"food\"]", null, "interests", "interests_too_many")]
    [InlineData("[\"cooking\"]", null, "interests", "interest_unknown")]
    public async Task Post_BadInterests_Returns400WithTheFieldCode(string interestsJson, string? noticed, string field, string code)
    {
        var child = await _fixture.NewChildAsync();
        var body = new
        {
            interests = JsonSerializer.Deserialize<string[]>(interestsJson),
            noticed,
            sessions = 6,
            minutesPerSession = 45,
        };

        var response = await child.Client.PostAsync("/quest-requests", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty(field).GetString());
    }

    [Theory]
    [InlineData(2, 45, "sessions", "sessions_out_of_range")]
    [InlineData(6, 200, "minutesPerSession", "minutes_out_of_range")]
    public async Task Post_SessionsOrMinutesOutOfRange_Returns400WithTheFieldCode(int sessions, int minutes, string field, string code)
    {
        var child = await _fixture.NewChildAsync();

        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(sessions: sessions, minutes: minutes));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty(field).GetString());
    }

    [Fact]
    public async Task Post_SixthRequestInOneUtcDay_Returns429DailyLimitReachedAndQueuesNothing()
    {
        var child = await _fixture.NewChildAsync();
        for (var i = 0; i < 5; i++)
        {
            await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        }

        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("daily_limit_reached", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(5L, await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{child.ChildId}'"""));
    }

    [Fact]
    public async Task Post_AfterTheLimitTheNextUtcDay_IsAllowedAgain()
    {
        var child = await _fixture.NewChildAsync();
        for (var i = 0; i < 5; i++)
        {
            await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
        _fixture.Clock.Advance(TimeSpan.FromHours(24));
        var tomorrow = await _fixture.LogInAgainAsync(child); // the child session lasts 60 minutes

        Assert.Equal(HttpStatusCode.Accepted, (await tomorrow.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
    }

    [Fact]
    public async Task Post_OneChildAtTheLimit_DoesNotLimitTheirSibling()
    {
        var child = await _fixture.NewChildAsync();
        var sibling = await _fixture.SiblingAsync(child, "Thandi");
        for (var i = 0; i < 5; i++)
        {
            await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await sibling.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
    }

    [Fact]
    public async Task Get_AnotherChildsRequestInTheSameFamily_Returns404()
    {
        var child = await _fixture.NewChildAsync();
        var sibling = await _fixture.SiblingAsync(child, "Thandi");
        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());

        var response = await sibling.Client.GetAsync($"/quest-requests/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("quest_request_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Get_AnotherFamilysRequest_Returns404()
    {
        var child = await _fixture.NewChildAsync();
        var stranger = await _fixture.NewChildAsync("Lerato");
        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Client.GetAsync($"/quest-requests/{id}")).StatusCode);
    }

    [Fact]
    public async Task ListInterests_Child_ReturnsEveryInterestWithKeyAndLabel()
    {
        var child = await _fixture.NewChildAsync();

        var response = await child.Client.GetAsync("/quest-requests/interests");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal(QuestInterests.All.Count, body.GetArrayLength());
        var first = body[0];
        Assert.Equal("football", first.GetProperty("key").GetString());
        Assert.Equal("Football", first.GetProperty("label").GetString());
    }

    [Fact]
    public async Task ListInterests_AdultWithNoChildLoggedIn_Returns401()
    {
        var (parent, _, _) = await _fixture.SignUpParentAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await parent.GetAsync("/quest-requests/interests")).StatusCode);
    }

    [Fact]
    public async Task Get_UnknownId_Returns404()
    {
        var child = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await child.Client.GetAsync($"/quest-requests/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Post_AdultWithNoChildLoggedIn_IsRefusedAndNothingIsQueued()
    {
        var (parent, _, _) = await _fixture.SignUpParentAsync();

        var response = await parent.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_fixture.Generator.Seen);
    }

    [Fact]
    public async Task Post_NotSignedIn_Returns401()
    {
        using var client = _fixture.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/quest-requests/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Post_Ready_StoresEveryAiCallWithNoPromptReplyOrChildData()
    {
        var child = await _fixture.NewChildAsync("Nomvula");
        var before = await CountAsync("quest-generation") + await CountAsync("safety-review");

        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody(["food"], "how bread rises"));
        await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        Assert.Equal(before + 2, await CountAsync("quest-generation") + await CountAsync("safety-review"));
        Assert.True(await CountAsync("safety-review") >= 1);
        var rows = await _fixture.ScalarAsync<string>("""SELECT string_agg(t::text, ' ') FROM insights."AiCallLogs" t""");
        Assert.DoesNotContain("Nomvula", rows, StringComparison.Ordinal);
        Assert.DoesNotContain(child.ChildId.ToString(), rows, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("how bread rises", rows, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Post_FailedCallsAndRejections_AreStoredWithOutcomeAndCodes()
    {
        var child = await _fixture.NewChildAsync();
        _fixture.Generator.Behavior = _ => Task.FromResult(ScriptedQuestGenerator.ProviderTimeout());
        var before = await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."AiCallLogs" WHERE "Outcome" = 'timeout' """);

        var id = await PostAsync(child.Client, QuestRequestApiFixture.ValidBody());
        await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        Assert.Equal(before + QuestGenerationPipeline.MaxAttempts, await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."AiCallLogs" WHERE "Outcome" = 'timeout' """));
    }

    private static QuestRuleData QuestFixtures() => QuestRuleData.LoadEmbedded();

    private async Task<long> CountAsync(string purpose) =>
        await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM insights."AiCallLogs" WHERE "Purpose" = '{purpose}'""");
}
