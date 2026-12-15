using System.Net;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.IntegrationTests.Families;

namespace NextGenMinds.IntegrationTests.Quests;

public sealed class ApprovalEndpointTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;

    // Earlier tests leave jobs behind; let them finish so they cannot touch this test's script.
    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>The child asks for a project and sends it to the parent. Returns the Quest id.</summary>
    private static async Task<Guid> SentQuestAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football", "music"]));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);
        Assert.Equal("Ready", done.GetProperty("status").GetString());
        var questId = done.GetProperty("questId").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);
        return questId;
    }

    /// <summary>The same family on a browser with only the adult signed in (no child session).</summary>
    private async Task<CookieClient> ParentOfAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        return parent;
    }

    private Task<string?> StatusAsync(Guid questId) =>
        _fixture.ScalarAsync<string>($"""SELECT "Status" FROM quests."Quests" WHERE "Id" = '{questId}'""");

    private Task<long> AssignmentCountAsync(Guid questId) =>
        _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM missions."QuestAssignments" WHERE "QuestId" = '{questId}'""");

    [Fact]
    public async Task List_SentQuests_ShowsOnlyOwnFamilyAwaitingApprovalNewestFirstWithChildNames()
    {
        var first = await _fixture.NewChildAsync("Lwazi");
        var second = await _fixture.SiblingAsync(first, "Thandi");
        var stranger = await _fixture.NewChildAsync("Lerato");
        var older = await SentQuestAsync(first);
        _fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var newer = await SentQuestAsync(second);
        await SentQuestAsync(stranger);
        // A third project the child has not sent yet is not listed.
        var draft = await first.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());
        await QuestRequestApiFixture.WaitUntilFinishedAsync(first.Client, (await CookieClient.ReadAsync(draft)).GetProperty("id").GetGuid());
        var parent = await ParentOfAsync(first);

        var response = await parent.GetAsync("/approvals");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cards = (await CookieClient.ReadAsync(response)).EnumerateArray().ToList();
        Assert.Equal([newer, older], cards.Select(c => c.GetProperty("questId").GetGuid()));
        Assert.Equal(["Thandi", "Lwazi"], cards.Select(c => c.GetProperty("childName").GetString()));
        Assert.Equal([second.ChildId, first.ChildId], cards.Select(c => c.GetProperty("childId").GetGuid()));
    }

    [Fact]
    public async Task List_SchemaV2Quest_ShowsTheGeneratedCoachQuestionOnEveryMission()
    {
        var child = await _fixture.NewChildAsync();
        await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var card = (await CookieClient.ReadAsync(await parent.GetAsync("/approvals"))).EnumerateArray().Single();

        var questions = card.GetProperty("missions").EnumerateArray().Select(m => m.GetProperty("coachQuestion").GetString()!).ToList();
        Assert.All(questions, q => Assert.EndsWith("?", q, StringComparison.Ordinal));
        Assert.Equal(questions.Count, questions.Distinct().Count());
    }

    [Fact]
    public async Task List_SchemaV1Quest_ShowsTheFixedQuestionForEachPillar()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        await _fixture.MakeSchemaV1Async(questId);
        var parent = await ParentOfAsync(child);

        var card = (await CookieClient.ReadAsync(await parent.GetAsync("/approvals"))).EnumerateArray().Single();

        Assert.All(card.GetProperty("missions").EnumerateArray(), m =>
            Assert.Equal(
                CoachFallback.For(Enum.Parse<Pillar>(m.GetProperty("pillar").GetString()!)),
                m.GetProperty("coachQuestion").GetString()));
    }

    [Fact]
    public async Task List_NothingSent_ReturnsAnEmptyList()
    {
        var child = await _fixture.NewChildAsync();
        var parent = await ParentOfAsync(child);

        var response = await parent.GetAsync("/approvals");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await CookieClient.ReadAsync(response)).EnumerateArray());
    }

    [Fact]
    public async Task List_Card_HasEverythingTheApprovalScreenShows()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var card = (await CookieClient.ReadAsync(await parent.GetAsync("/approvals"))).EnumerateArray().Single();

        Assert.Equal(questId, card.GetProperty("questId").GetGuid());
        Assert.False(string.IsNullOrWhiteSpace(card.GetProperty("title").GetString()));
        Assert.True(card.GetProperty("sessions").GetInt32() > 0);
        Assert.True(card.GetProperty("minutesPerSession").GetInt32() > 0);
        Assert.True(card.GetProperty("estimatedTotalCostZar").GetDecimal() >= 0);
        Assert.NotEmpty(card.GetProperty("adultSteps").EnumerateArray());
        Assert.NotEmpty(card.GetProperty("safetyNotes").EnumerateArray());
        var missions = card.GetProperty("missions").EnumerateArray().ToList();
        Assert.Equal(missions.Count, card.GetProperty("missionCount").GetInt32());
        Assert.Equal(Enumerable.Range(1, missions.Count), missions.Select(m => m.GetProperty("order").GetInt32()));
        Assert.Equal("Show", missions[^1].GetProperty("pillar").GetString());
        Assert.All(missions, m =>
        {
            Assert.False(string.IsNullOrWhiteSpace(m.GetProperty("title").GetString()));
            Assert.True(m.GetProperty("minutes").GetInt32() > 0);
        });
        Assert.True(card.GetProperty("sentAt").GetDateTimeOffset() > DateTimeOffset.UtcNow.AddHours(-1));
    }

    [Fact]
    public async Task Approve_AwaitingQuest_Returns204ApprovesItAndCreatesOneAssignmentForThatChild()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await parent.PostAsync($"/approvals/{questId}/approve");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Approved", await StatusAsync(questId));
        Assert.Equal(1L, await AssignmentCountAsync(questId));
        var assignment = await _fixture.ScalarAsync<string>($"""
            SELECT "FamilyId"::text || '|' || "ChildId"::text || '|' || "Status"
            FROM missions."QuestAssignments" WHERE "QuestId" = '{questId}'
            """);
        var familyId = await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM quests."Quests" WHERE "Id" = '{questId}'""");
        Assert.Equal($"{familyId}|{child.ChildId}|Active", assignment);
        Assert.Empty((await CookieClient.ReadAsync(await parent.GetAsync("/approvals"))).EnumerateArray());
    }

    [Fact]
    public async Task Approve_Twice_Returns409AndStillExactlyOneAssignment()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);
        await parent.PostAsync($"/approvals/{questId}/approve");

        var again = await parent.PostAsync($"/approvals/{questId}/approve");

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("quest_not_awaiting_approval", (await CookieClient.ReadAsync(again)).GetProperty("code").GetString());
        Assert.Equal(1L, await AssignmentCountAsync(questId));
    }

    [Fact]
    public async Task Approve_FourAtOnce_OneSucceedsOthersConflictOneAssignment()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => parent.PostAsync($"/approvals/{questId}/approve")));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1L, await AssignmentCountAsync(questId));
        Assert.Equal("Approved", await StatusAsync(questId));
    }

    [Fact]
    public async Task ApproveAndReject_AtOnce_OneWinsAndRejectLeavesNoAssignment()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var responses = await Task.WhenAll(
            parent.PostAsync($"/approvals/{questId}/approve"),
            parent.PostAsync($"/approvals/{questId}/reject"));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var status = await StatusAsync(questId);
        Assert.Equal(status == "Approved" ? 1L : 0L, await AssignmentCountAsync(questId));
    }

    [Fact]
    public async Task Reject_AwaitingQuest_Returns204RejectsItWithNoAssignment()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);

        var response = await parent.PostAsync($"/approvals/{questId}/reject");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("Rejected", await StatusAsync(questId));
        Assert.Equal(0L, await AssignmentCountAsync(questId));
        Assert.Empty((await CookieClient.ReadAsync(await parent.GetAsync("/approvals"))).EnumerateArray());
    }

    [Fact]
    public async Task ApproveOrRejectAfterAnAnswer_Returns409AndChangesNothing()
    {
        var child = await _fixture.NewChildAsync();
        var rejected = await SentQuestAsync(child);
        var approved = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);
        await parent.PostAsync($"/approvals/{rejected}/reject");
        await parent.PostAsync($"/approvals/{approved}/approve");

        Assert.Equal(HttpStatusCode.Conflict, (await parent.PostAsync($"/approvals/{rejected}/approve")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await parent.PostAsync($"/approvals/{rejected}/reject")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await parent.PostAsync($"/approvals/{approved}/reject")).StatusCode);

        Assert.Equal("Rejected", await StatusAsync(rejected));
        Assert.Equal("Approved", await StatusAsync(approved));
        Assert.Equal(0L, await AssignmentCountAsync(rejected));
        Assert.Equal(1L, await AssignmentCountAsync(approved));
    }

    [Fact]
    public async Task ApproveOrReject_QuestStillDraft_Returns409()
    {
        var child = await _fixture.NewChildAsync();
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid());
        var questId = done.GetProperty("questId").GetGuid();
        var parent = await ParentOfAsync(child);

        Assert.Equal(HttpStatusCode.Conflict, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await parent.PostAsync($"/approvals/{questId}/reject")).StatusCode);

        Assert.Equal("Draft", await StatusAsync(questId));
        Assert.Equal(0L, await AssignmentCountAsync(questId));
    }

    [Fact]
    public async Task ApproveOrReject_AnotherFamilysQuestOrUnknownId_Returns404AndChangesNothing()
    {
        var owner = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(owner);
        var stranger = await ParentOfAsync(await _fixture.NewChildAsync("Lerato"));

        var approve = await stranger.PostAsync($"/approvals/{questId}/approve");
        var reject = await stranger.PostAsync($"/approvals/{questId}/reject");
        var unknown = await stranger.PostAsync($"/approvals/{Guid.NewGuid()}/approve");

        Assert.Equal(HttpStatusCode.NotFound, approve.StatusCode);
        Assert.Equal("quest_not_found", (await CookieClient.ReadAsync(approve)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.NotFound, reject.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("AwaitingApproval", await StatusAsync(questId));
        Assert.Equal(0L, await AssignmentCountAsync(questId));
    }

    [Fact]
    public async Task Endpoints_ChildSession_Return403AndChangeNothing()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);

        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.GetAsync("/approvals")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.PostAsync($"/approvals/{questId}/approve")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await child.Client.PostAsync($"/approvals/{questId}/reject")).StatusCode);

        Assert.Equal("AwaitingApproval", await StatusAsync(questId));
        Assert.Equal(0L, await AssignmentCountAsync(questId));
    }

    [Fact]
    public async Task Endpoints_KidModeOn_Return403AndChangeNothing()
    {
        var child = await _fixture.NewChildAsync();
        var questId = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);
        (await parent.PostAsync("/auth/kid-mode")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await parent.GetAsync("/approvals")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);

        Assert.Equal("AwaitingApproval", await StatusAsync(questId));
    }

    [Fact]
    public async Task Endpoints_NobodySignedIn_Return401()
    {
        var anonymous = _fixture.CreateClient();
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/approvals")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"/approvals/{id}/approve")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"/approvals/{id}/reject")).StatusCode);
    }

    [Fact]
    public async Task ChildGet_AfterTheParentAnswers_ShowsApprovedOrRejected()
    {
        var child = await _fixture.NewChildAsync();
        var approved = await SentQuestAsync(child);
        var rejected = await SentQuestAsync(child);
        var parent = await ParentOfAsync(child);
        await parent.PostAsync($"/approvals/{approved}/approve");
        await parent.PostAsync($"/approvals/{rejected}/reject");

        var approvedView = await CookieClient.ReadAsync(await child.Client.GetAsync($"/quests/{approved}"));
        var rejectedView = await CookieClient.ReadAsync(await child.Client.GetAsync($"/quests/{rejected}"));

        Assert.Equal("Approved", approvedView.GetProperty("status").GetString());
        Assert.Equal("Rejected", rejectedView.GetProperty("status").GetString());
    }
}
