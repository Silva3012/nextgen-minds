using System.Net;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>S2.4: a child is offered an approved Quest made for another family, and can take a Draft copy of it.</summary>
public sealed class QuestLibraryEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private static readonly object _footballBody = new { interests = new[] { "football" }, sessions = 6, minutesPerSession = 45 };

    private readonly QuestRequestApiFixture _fixture = fixture;

    // Earlier tests leave jobs and library Quests behind. Retire the old ones so each test sees only what it made.
    public async Task InitializeAsync()
    {
        await _fixture.StartCleanAsync();
        await _fixture.ExecuteAsync("""UPDATE quests."Quests" SET "Status" = 'Rejected' WHERE "Status" = 'Approved'""");
        await _fixture.ExecuteAsync("""DELETE FROM insights."AiCallLogs" """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>The child asks for a project (through the AI path), sends it, and their parent approves it. Returns the Quest id.</summary>
    private async Task<Guid> ApprovedQuestAsync(
        QuestRequestApiFixture.ChildLogin child,
        string[]? interests = null,
        string? noticed = null,
        int sessions = 6,
        int minutes = 45)
    {
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(interests, noticed, sessions, minutes));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);
        Assert.Equal("Ready", done.GetProperty("status").GetString());
        var questId = done.GetProperty("questId").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);

        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);
        return questId;
    }

    private static Task<HttpResponseMessage> MatchAsync(
        QuestRequestApiFixture.ChildLogin child,
        string[]? interests = null,
        string? noticed = null,
        int sessions = 6,
        int minutes = 45) =>
        child.Client.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody(interests, noticed, sessions, minutes));

    private static Task<HttpResponseMessage> UseAsync(
        QuestRequestApiFixture.ChildLogin child,
        Guid libraryQuestId,
        string[]? interests = null,
        int sessions = 6,
        int minutes = 45) =>
        child.Client.PostAsync(
            $"/quest-library/{libraryQuestId}/use",
            new { interests = interests ?? ["football"], sessions, minutesPerSession = minutes });

    private Task<string?> StatusAsync(Guid questId) =>
        _fixture.ScalarAsync<string>($"""SELECT "Status" FROM quests."Quests" WHERE "Id" = '{questId}'""");

    private Task<long> RequestCountAsync(Guid childId) =>
        _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "ChildId" = '{childId}'""");

    [Fact]
    public async Task Match_ApprovedQuestOfAnotherFamily_ReturnsTheOfferWithoutAnythingOfThatFamily()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var libraryId = await ApprovedQuestAsync(owner, ["football", "music"]);
        var other = await _fixture.NewChildAsync("Other");

        var response = await MatchAsync(other, ["football", "music", "space"]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var offer = await CookieClient.ReadAsync(response);
        Assert.Equal(libraryId, offer.GetProperty("libraryQuestId").GetGuid());
        Assert.False(string.IsNullOrWhiteSpace(offer.GetProperty("title").GetString()));
        Assert.Equal(["Football", "Music"], offer.GetProperty("interests").EnumerateArray().Select(i => i.GetString()));
        Assert.Equal(6, offer.GetProperty("sessions").GetInt32());
        Assert.Equal(45, offer.GetProperty("minutesPerSession").GetInt32());
        Assert.True(offer.GetProperty("missionCount").GetInt32() >= 5);
        var raw = offer.GetRawText();
        Assert.DoesNotContain(owner.ChildId.ToString(), raw, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(
            ["interests", "libraryQuestId", "minutesPerSession", "missionCount", "sessions", "title"],
            offer.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Match_NothingInTheLibrary_Returns204()
    {
        var child = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(child)).StatusCode);
    }

    [Fact]
    public async Task Match_TheSourceRequestUsedFreeText_Returns204()
    {
        var owner = await _fixture.NewChildAsync();
        await ApprovedQuestAsync(owner, ["football"], noticed: "my dog barks");
        var other = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(other, ["football"])).StatusCode);
    }

    [Fact]
    public async Task Match_TheChildTypedNoticedText_Returns204EvenWithAMatchInTheLibrary()
    {
        var owner = await _fixture.NewChildAsync();
        await ApprovedQuestAsync(owner, ["football"]);
        var other = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(other, ["football"], noticed: "my dog barks")).StatusCode);
    }

    [Theory]
    [InlineData(5, 45)]
    [InlineData(6, 30)]
    public async Task Match_DifferentSessionsOrMinutes_Returns204(int sessions, int minutes)
    {
        var owner = await _fixture.NewChildAsync();
        await ApprovedQuestAsync(owner, ["football"]);
        var other = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(other, ["football"], sessions: sessions, minutes: minutes)).StatusCode);
    }

    [Fact]
    public async Task Match_TheQuestHasAnInterestTheChildDidNotPick_Returns204()
    {
        var owner = await _fixture.NewChildAsync();
        await ApprovedQuestAsync(owner, ["football", "music"]);
        var other = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(other, ["football"])).StatusCode);
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("AwaitingApproval")]
    [InlineData("Replaced")]
    [InlineData("Rejected")]
    public async Task Match_TheQuestIsNotApproved_Returns204(string status)
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        await _fixture.ExecuteAsync($"""UPDATE quests."Quests" SET "Status" = '{status}' WHERE "Id" = '{libraryId}'""");
        var other = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(other, ["football"])).StatusCode);
    }

    [Fact]
    public async Task Match_TheChildsOwnApprovedQuest_Returns204()
    {
        var owner = await _fixture.NewChildAsync();
        await ApprovedQuestAsync(owner, ["football"]);

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(owner, ["football"])).StatusCode);
    }

    [Fact]
    public async Task Match_ASiblingsApprovedQuest_IsOffered()
    {
        var first = await _fixture.NewChildAsync("First");
        var second = await _fixture.SiblingAsync(first, "Second");
        var libraryId = await ApprovedQuestAsync(first, ["football"]);

        var response = await MatchAsync(second, ["football"]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(libraryId, (await CookieClient.ReadAsync(response)).GetProperty("libraryQuestId").GetGuid());
    }

    [Fact]
    public async Task Match_ACopyIsNeverOfferedAgainAndTheChildDoesNotGetTheSameQuestTwice()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();
        var copyId = (await CookieClient.ReadAsync(await UseAsync(taker, libraryId))).GetProperty("questId").GetGuid();
        // Even once the copy is approved it is a copy, not an original.
        await _fixture.ExecuteAsync($"""UPDATE quests."Quests" SET "Status" = 'Approved' WHERE "Id" = '{copyId}'""");
        var third = await _fixture.NewChildAsync();

        var forTaker = await MatchAsync(taker, ["football"]);
        var forThird = await MatchAsync(third, ["football"]);

        Assert.Equal(HttpStatusCode.NoContent, forTaker.StatusCode);
        Assert.Equal(HttpStatusCode.OK, forThird.StatusCode);
        Assert.Equal(libraryId, (await CookieClient.ReadAsync(forThird)).GetProperty("libraryQuestId").GetGuid());
    }

    [Fact]
    public async Task Match_SeveralMatch_PrefersMostInterestsInCommon()
    {
        var owner = await _fixture.NewChildAsync();
        await ApprovedQuestAsync(owner, ["football"]);
        var wider = await ApprovedQuestAsync(owner, ["football", "music"]);
        var other = await _fixture.NewChildAsync();

        var offer = await CookieClient.ReadAsync(await MatchAsync(other, ["football", "music", "space"]));

        Assert.Equal(wider, offer.GetProperty("libraryQuestId").GetGuid());
    }

    [Fact]
    public async Task Match_SameOverlap_PrefersTheNewestApproval()
    {
        var owner = await _fixture.NewChildAsync();
        var older = await ApprovedQuestAsync(owner, ["football"]);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        var newer = await ApprovedQuestAsync(owner, ["football"]);
        var other = await _fixture.NewChildAsync();

        var offer = await CookieClient.ReadAsync(await MatchAsync(other, ["football"]));

        Assert.Equal(newer, offer.GetProperty("libraryQuestId").GetGuid());
        Assert.NotEqual(older, newer);
    }

    [Fact]
    public async Task Match_InvalidBody_Returns400()
    {
        var child = await _fixture.NewChildAsync();

        var response = await MatchAsync(child, ["not-an-interest"]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("interest_unknown", (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty("interests").GetString());
    }

    [Fact]
    public async Task Use_MatchingQuest_Returns201AndGivesTheChildAnOwnDraftWithNothingOfTheOtherFamily()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var libraryId = await ApprovedQuestAsync(owner, ["football", "music"]);
        var taker = await _fixture.NewChildAsync("Taker");

        var response = await UseAsync(taker, libraryId, ["football", "music"]);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var copyId = (await CookieClient.ReadAsync(response)).GetProperty("questId").GetGuid();
        Assert.NotEqual(libraryId, copyId);
        Assert.Equal("Draft", await StatusAsync(copyId));
        Assert.Equal(
            1L,
            await _fixture.ScalarAsync<long>(
                $"""SELECT COUNT(*) FROM quests."Quests" q JOIN families."Children" c ON c."Id" = q."ChildId" WHERE q."Id" = '{copyId}' AND q."ChildId" = '{taker.ChildId}' AND q."LibrarySourceQuestId" = '{libraryId}' AND q."FamilyId" = c."FamilyId" """));
        var view = await CookieClient.ReadAsync(await taker.Client.GetAsync($"/quests/{copyId}"));
        Assert.Equal("Draft", view.GetProperty("status").GetString());
        Assert.Equal(["Football", "Music"], view.GetProperty("interests").EnumerateArray().Select(i => i.GetString()));
        Assert.False(view.GetProperty("hasNoticedText").GetBoolean());
        // The original stays the owner's and is untouched.
        Assert.Equal("Approved", await StatusAsync(libraryId));
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.GetAsync($"/quests/{copyId}")).StatusCode);
    }

    [Fact]
    public async Task Use_MatchingQuest_StoresADoneRequestForTheChildWithTheirPicks()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();

        var copyId = (await CookieClient.ReadAsync(await UseAsync(taker, libraryId, ["football", "space"]))).GetProperty("questId").GetGuid();

        Assert.Equal(
            1L,
            await _fixture.ScalarAsync<long>(
                $"""SELECT COUNT(*) FROM quests."QuestRequests" r JOIN quests."Quests" q ON q."QuestRequestId" = r."Id" WHERE q."Id" = '{copyId}' AND r."QuestId" = q."Id" AND r."Status" = 'Ready' AND r."ChildId" = '{taker.ChildId}' AND NOT r."UsedFreeText" AND r."NoticedText" IS NULL AND r."Sessions" = 6 AND r."MinutesPerSession" = 45 AND r."Interests" = ARRAY['football','space']"""));
    }

    [Fact]
    public async Task Use_MakesNoAiCallAndWritesNoAiCallLog()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();
        await _fixture.StartCleanAsync();
        await _fixture.ExecuteAsync("""DELETE FROM insights."AiCallLogs" """);

        Assert.Equal(HttpStatusCode.Created, (await UseAsync(taker, libraryId)).StatusCode);
        await MatchAsync(taker);

        Assert.Empty(_fixture.Generator.Seen);
        Assert.Equal(0L, await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."AiCallLogs" """));
    }

    [Fact]
    public async Task Use_OnACopy_GiveMeANewIdeaQueuesANormalAiRequestWithTheSameInputs()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football", "music"]);
        var taker = await _fixture.NewChildAsync();
        var copyId = (await CookieClient.ReadAsync(await UseAsync(taker, libraryId, ["football", "music"]))).GetProperty("questId").GetGuid();
        await _fixture.StartCleanAsync();

        var response = await taker.Client.PostAsync($"/quests/{copyId}/regenerate");

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var requestId = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(taker.Client, requestId);
        Assert.Equal("Ready", done.GetProperty("status").GetString());
        Assert.Single(_fixture.Generator.Seen);
        Assert.Equal("Replaced", await StatusAsync(copyId));
    }

    [Fact]
    public async Task Use_CountsTowardTheDailyLimit_AndTheSixthIsRefused()
    {
        var libraryIds = new List<Guid>();
        for (var i = 0; i < 6; i++)
        {
            // A child can only ask five times a day, so each library Quest comes from its own family.
            libraryIds.Add(await ApprovedQuestAsync(await _fixture.NewChildAsync(), ["football"]));
        }

        var taker = await _fixture.NewChildAsync();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await UseAsync(taker, libraryIds[i])).StatusCode);
        }

        var response = await UseAsync(taker, libraryIds[5]);

        Assert.Equal(5L, await RequestCountAsync(taker.ChildId));
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("daily_limit_reached", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Use_AfterFourRequests_TheCopyIsTheFifthAndTheNextRequestIsRefused()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();
        for (var i = 0; i < 4; i++)
        {
            await taker.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["space"]));
        }

        Assert.Equal(HttpStatusCode.Created, (await UseAsync(taker, libraryId)).StatusCode);
        var next = await taker.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["space"]));

        Assert.Equal(HttpStatusCode.TooManyRequests, next.StatusCode);
    }

    [Fact]
    public async Task Use_TheFamilyIsAtItsDailyCap_Returns429FamilyDailyLimitReachedAndMakesNoCopy()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var first = await _fixture.NewChildAsync("Ayanda");
        var second = await _fixture.SiblingAsync(first, "Bongi");
        var third = await _fixture.SiblingAsync(first, "Cebo");
        for (var i = 0; i < 5; i++)
        {
            await first.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["space"]));
            await second.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["space"]));
        }

        var response = await UseAsync(third, libraryId);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var body = await CookieClient.ReadAsync(response);
        Assert.Equal("family_daily_limit_reached", body.GetProperty("code").GetString());
        Assert.Equal(
            0L,
            await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "ChildId" = '{third.ChildId}' AND "LibrarySourceQuestId" IS NOT NULL"""));
    }

    [Fact]
    public async Task Use_MonthlyCostCapReached_StillWorks()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();
        await _fixture.ExecuteAsync(
            $"""
            INSERT INTO insights."AiCallLogs" ("Id","Purpose","PromptVersion","Model","InputTokens","OutputTokens","CostUsd","LatencyMs","Outcome","RejectionCodes","CreatedAt")
            VALUES (gen_random_uuid(),'quest-generation','v1','m',1,1,100,1,'succeeded',ARRAY[]::text[],'{_fixture.Clock.GetUtcNow():O}');
            """);

        var request = await taker.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["space"]));
        var use = await UseAsync(taker, libraryId);

        Assert.Equal(HttpStatusCode.TooManyRequests, request.StatusCode);
        Assert.Equal(HttpStatusCode.Created, use.StatusCode);
    }

    [Fact]
    public async Task Use_TheSameQuestTwice_SecondIs404AndThereIsOneCopy()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => UseAsync(taker, libraryId)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.NotFound));
        Assert.Equal(
            1L,
            await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "ChildId" = '{taker.ChildId}' AND "LibrarySourceQuestId" IS NOT NULL"""));
    }

    [Fact]
    public async Task Use_TheCopyStillNeedsThisFamilysParent_NotApprovableAsDraftNorByTheOriginalFamily()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync("Taker");
        var copyId = (await CookieClient.ReadAsync(await UseAsync(taker, libraryId))).GetProperty("questId").GetGuid();

        var takerParent = _fixture.CreateClient();
        (await takerParent.PostAsync("/auth/signin", new { email = taker.Email, password = taker.Password })).EnsureSuccessStatusCode();
        var ownerParent = _fixture.CreateClient();
        (await ownerParent.PostAsync("/auth/signin", new { email = owner.Email, password = owner.Password })).EnsureSuccessStatusCode();

        // Not approved on arrival, and not approvable before the child sends it.
        Assert.Equal("Draft", await StatusAsync(copyId));
        Assert.Equal(HttpStatusCode.Conflict, (await takerParent.PostAsync($"/approvals/{copyId}/approve")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ownerParent.PostAsync($"/approvals/{copyId}/approve")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await taker.Client.PostAsync($"/quests/{copyId}/send")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ownerParent.PostAsync($"/approvals/{copyId}/approve")).StatusCode);
        var list = await CookieClient.ReadAsync(await ownerParent.GetAsync("/approvals"));
        Assert.DoesNotContain(copyId.ToString(), list.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("AwaitingApproval", await StatusAsync(copyId));

        Assert.Equal(HttpStatusCode.NoContent, (await takerParent.PostAsync($"/approvals/{copyId}/approve")).StatusCode);
        Assert.Equal("Approved", await StatusAsync(copyId));
    }

    [Fact]
    public async Task Match_AnApprovedCopy_IsNeverOfferedToAThirdChild()
    {
        var owner = await _fixture.NewChildAsync("Owner");
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync("Taker");
        var copyId = (await CookieClient.ReadAsync(await UseAsync(taker, libraryId))).GetProperty("questId").GetGuid();
        await _fixture.ExecuteAsync($"""UPDATE quests."Quests" SET "Status" = 'Approved' WHERE "Id" = '{copyId}'""");
        await _fixture.ExecuteAsync($"""UPDATE quests."Quests" SET "Status" = 'Rejected' WHERE "Id" = '{libraryId}'""");
        var third = await _fixture.NewChildAsync("Third");

        Assert.Equal(HttpStatusCode.NoContent, (await MatchAsync(third)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await UseAsync(third, copyId)).StatusCode);
    }

    [Theory]
    [InlineData("Status")]
    [InlineData("Interests")]
    [InlineData("Minutes")]
    [InlineData("Sessions")]
    [InlineData("FreeText")]
    [InlineData("Unknown")]
    public async Task Use_QuestNoLongerMatches_Returns404LibraryQuestNotFoundAndMakesNothing(string reason)
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football", "music"]);
        var taker = await _fixture.NewChildAsync();
        var asked = reason == "Unknown" ? Guid.NewGuid() : libraryId;
        var interests = reason == "Interests" ? new[] { "football" } : ["football", "music"];
        var sessions = reason == "Sessions" ? 5 : 6;
        var minutes = reason == "Minutes" ? 30 : 45;
        if (reason == "Status")
        {
            await _fixture.ExecuteAsync($"""UPDATE quests."Quests" SET "Status" = 'Rejected' WHERE "Id" = '{libraryId}'""");
        }

        if (reason == "FreeText")
        {
            await _fixture.ExecuteAsync(
                $"""UPDATE quests."QuestRequests" SET "UsedFreeText" = true WHERE "Id" = (SELECT "QuestRequestId" FROM quests."Quests" WHERE "Id" = '{libraryId}')""");
        }

        var response = await UseAsync(taker, asked, interests, sessions, minutes);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("library_quest_not_found", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0L, await RequestCountAsync(taker.ChildId));
    }

    [Fact]
    public async Task Use_TheChildsOwnQuest_Returns404()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);

        Assert.Equal(HttpStatusCode.NotFound, (await UseAsync(owner, libraryId)).StatusCode);
    }

    [Fact]
    public async Task Use_ACopyAsTheSource_Returns404()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();
        var copyId = (await CookieClient.ReadAsync(await UseAsync(taker, libraryId))).GetProperty("questId").GetGuid();
        await _fixture.ExecuteAsync($"""UPDATE quests."Quests" SET "Status" = 'Approved' WHERE "Id" = '{copyId}'""");
        var third = await _fixture.NewChildAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await UseAsync(third, copyId)).StatusCode);
    }

    [Fact]
    public async Task Use_ContentThatFailsTheQuestRulesNow_Returns409LibraryQuestInvalidAndMakesNothing()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        // The stored Quest is still readable JSON, but it breaks the rules (no missions).
        await _fixture.ExecuteAsync($$"""UPDATE quests."Quests" SET "Content" = jsonb_set("Content", '{missions}', '[]'::jsonb) WHERE "Id" = '{{libraryId}}'""");
        var taker = await _fixture.NewChildAsync();

        var response = await UseAsync(taker, libraryId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("library_quest_invalid", (await CookieClient.ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0L, await RequestCountAsync(taker.ChildId));
    }

    [Fact]
    public async Task Use_InvalidBody_Returns400()
    {
        var owner = await _fixture.NewChildAsync();
        var libraryId = await ApprovedQuestAsync(owner, ["football"]);
        var taker = await _fixture.NewChildAsync();

        var response = await UseAsync(taker, libraryId, ["football"], sessions: 1);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("sessions_out_of_range", (await CookieClient.ReadAsync(response)).GetProperty("fieldCodes").GetProperty("sessions").GetString());
    }

    [Fact]
    public async Task Endpoints_NobodySignedIn_Return401()
    {
        var anonymous = _fixture.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody())).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.PostAsync($"/quest-library/{Guid.NewGuid()}/use", _footballBody)).StatusCode);
    }

    [Fact]
    public async Task Endpoints_AdultWithNoChildSession_AreRefused()
    {
        var (parent, _, _) = await _fixture.SignUpParentAsync();

        var match = await parent.PostAsync("/quest-library/match", QuestRequestApiFixture.ValidBody());
        var use = await parent.PostAsync($"/quest-library/{Guid.NewGuid()}/use", _footballBody);

        Assert.Contains(match.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
        Assert.Contains(use.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }
}
