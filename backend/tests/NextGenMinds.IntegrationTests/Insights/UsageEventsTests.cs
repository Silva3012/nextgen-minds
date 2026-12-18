using System.Globalization;
using System.Net;
using System.Text.Json;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Portfolio;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Insights;

/// <summary>D-030: every usage event is recorded once, where the fact happens, with ids and a kind only; and a Quest's AI cost adds up.</summary>
public sealed class UsageEventsTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public Task InitializeAsync() => _fixture.StartCleanAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<Guid> FamilyOfAsync(Guid childId) =>
        await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM families."Children" WHERE "Id" = '{childId}'""");

    private async Task<long> CountAsync(Guid familyId, string kind) =>
        await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}' AND "Kind" = '{kind}'""");

    private async Task<CookieClient> ParentOfAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var parent = _fixture.CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        return parent;
    }

    private static async Task<(Guid RequestId, Guid QuestId)> RequestQuestAsync(QuestRequestApiFixture.ChildLogin child)
    {
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody(["football", "music"]));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);
        return (id, done.GetProperty("questId").GetGuid());
    }

    [Fact]
    public async Task Events_AWholeProject_AreRecordedOnceEachWithTheRightSubjects()
    {
        var child = await _fixture.NewChildAsync();
        var familyId = await FamilyOfAsync(child.ChildId);
        var (_, questId) = await RequestQuestAsync(child);
        Assert.Equal(1L, await CountAsync(familyId, "QuestGenerated"));
        Assert.Equal(0L, await CountAsync(familyId, "QuestApproved"));

        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);
        var parent = await ParentOfAsync(child);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode); // answered twice
        Assert.Equal(1L, await CountAsync(familyId, "QuestApproved"));

        var lookup = await CookieClient.ReadAsync(await child.Client.GetAsync($"/assignments/by-quest/{questId}"));
        var assignmentId = lookup.GetProperty("assignmentId").GetGuid();
        var assignment = await CookieClient.ReadAsync(await child.Client.GetAsync($"/assignments/{assignmentId}"));
        var keys = assignment.GetProperty("missions").EnumerateArray().Select(m => m.GetProperty("key").GetString()!).ToList();
        foreach (var key in keys)
        {
            await _evidence.AddAsync(child.Client, assignmentId, key);
            Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/assignments/{assignmentId}/missions/{key}/complete")).StatusCode);
            // A double tap on Finish is not a second mission.
            Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/assignments/{assignmentId}/missions/{key}/complete")).StatusCode);
        }

        Assert.Equal(keys.Count, await CountAsync(familyId, "MissionFinished"));
        Assert.Equal(keys.Count, await CountAsync(familyId, "EvidenceAdded"));
        Assert.Equal(1L, await CountAsync(familyId, "ProjectFinished"));

        Assert.Equal(HttpStatusCode.NoContent, (await parent.PutAsync($"/quests/{questId}/rating", new { stars = 4, comment = "Loved it" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PutAsync($"/quests/{questId}/rating", new { stars = 5 })).StatusCode); // a changed mind
        Assert.Equal(1L, await CountAsync(familyId, "QuestRated"));

        // Subjects and children: the Quest, the assignment, the evidence; the child for the child's own actions.
        Assert.Equal(questId, await _fixture.ScalarAsync<Guid>($"""SELECT "SubjectId" FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}' AND "Kind" = 'QuestGenerated'"""));
        Assert.Equal(child.ChildId, await _fixture.ScalarAsync<Guid>($"""SELECT "ChildId" FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}' AND "Kind" = 'QuestGenerated'"""));
        Assert.Equal(questId, await _fixture.ScalarAsync<Guid>($"""SELECT "SubjectId" FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}' AND "Kind" = 'QuestApproved'"""));
        Assert.Equal(assignmentId, await _fixture.ScalarAsync<Guid>($"""SELECT "SubjectId" FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}' AND "Kind" = 'ProjectFinished'"""));
        Assert.Equal(questId, await _fixture.ScalarAsync<Guid>($"""SELECT "SubjectId" FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}' AND "Kind" = 'QuestRated'"""));
        Assert.Equal(
            keys.Count,
            await _fixture.ScalarAsync<long>(
                $"""SELECT COUNT(*) FROM insights."UsageEvents" e JOIN portfolio."Evidence" v ON v."Id" = e."SubjectId" WHERE e."FamilyId" = '{familyId}' AND e."Kind" = 'EvidenceAdded'"""));
        Assert.True(await _fixture.ScalarAsync<bool>($"""SELECT bool_and("OccurredAt" > now() - interval '1 day' AND "OccurredAt" < now() + interval '1 day') FROM insights."UsageEvents" WHERE "FamilyId" = '{familyId}'"""));
    }

    [Fact]
    public async Task Events_ARejectedProject_RecordsQuestRejectedOnce()
    {
        var child = await _fixture.NewChildAsync();
        var familyId = await FamilyOfAsync(child.ChildId);
        var (_, questId) = await RequestQuestAsync(child);
        await child.Client.PostAsync($"/quests/{questId}/send");
        var parent = await ParentOfAsync(child);

        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{questId}/reject")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await parent.PostAsync($"/approvals/{questId}/reject")).StatusCode);

        Assert.Equal(1L, await CountAsync(familyId, "QuestRejected"));
        Assert.Equal(0L, await CountAsync(familyId, "QuestApproved"));
    }

    [Fact]
    public async Task Events_AFailedGeneration_RecordsNoQuestGenerated()
    {
        var child = await _fixture.NewChildAsync();
        var familyId = await FamilyOfAsync(child.ChildId);
        _fixture.Generator.Behavior = _ => Task.FromResult(ScriptedQuestGenerator.ProviderTimeout());
        var response = await child.Client.PostAsync("/quest-requests", QuestRequestApiFixture.ValidBody());
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();

        var done = await QuestRequestApiFixture.WaitUntilFinishedAsync(child.Client, id);

        Assert.Equal("Failed", done.GetProperty("status").GetString());
        Assert.Equal(0L, await CountAsync(familyId, "QuestGenerated"));
        _fixture.Generator.Reset();
    }

    [Fact]
    public async Task Events_ForAnotherFamily_AreNotCounted()
    {
        var first = await _fixture.NewChildAsync("Ayanda");
        var second = await _fixture.NewChildAsync("Bongi");
        await RequestQuestAsync(first);

        Assert.Equal(0L, await CountAsync(await FamilyOfAsync(second.ChildId), "QuestGenerated"));
    }

    [Fact]
    public async Task UsageEventsTable_HasOnlyIdsAKindAndATime_AndEveryRowIsIdsOnly()
    {
        var columns = await _fixture.ScalarAsync<string>(
            """
            SELECT string_agg(column_name, ',' ORDER BY column_name)
            FROM information_schema.columns
            WHERE table_schema = 'insights' AND table_name = 'UsageEvents'
            """);

        Assert.Equal("ChildId,FamilyId,Id,Kind,OccurredAt,SubjectId", columns);
        Assert.Equal(
            0L,
            await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."UsageEvents" WHERE "Kind" !~ '^[A-Za-z]+$'"""));
    }

    [Fact]
    public async Task Logs_EachEvent_IsAStructuredLineWithKindAndFamilyOnly()
    {
        var child = await _fixture.NewChildAsync("Zanele");
        var familyId = await FamilyOfAsync(child.ChildId);

        await RequestQuestAsync(child);

        var line = Assert.Single(_fixture.Logs.Lines, l => l.Contains($"Usage QuestGenerated family {familyId}", StringComparison.Ordinal));
        Assert.DoesNotContain("Zanele", line, StringComparison.Ordinal);
        Assert.DoesNotContain(child.ChildId.ToString(), line, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cost_RetriesAndSafetyReview_AddUpPerQuestAndAreLogged()
    {
        var child = await _fixture.NewChildAsync();
        var attempts = 0;
        _fixture.Generator.Behavior = async request =>
        {
            if (Interlocked.Increment(ref attempts) == 1)
            {
                return ScriptedQuestGenerator.ProviderTimeout(); // costs 0.001 and is retried
            }

            var reply = await _fixture.Generator.Default(request);
            return Result<AiOutput<string>, AiFailure>.Success(reply.Value with { Call = reply.Value.Call with { CostUsd = 0.002m } });
        };

        var (requestId, questId) = await RequestQuestAsync(child);
        _fixture.Generator.Reset();

        var calls = await _fixture.ScalarAsync<long>($"""SELECT COUNT(*) FROM insights."AiCallLogs" WHERE "QuestRequestId" = '{requestId}'""");
        var total = await _fixture.ScalarAsync<decimal>($"""SELECT COALESCE(SUM("CostUsd"), 0) FROM insights."AiCallLogs" WHERE "QuestRequestId" = '{requestId}'""");
        Assert.Equal(3L, calls); // the timeout, the generation, the safety review
        Assert.Equal(0.003m, total);
        Assert.Contains(
            _fixture.Logs.Lines,
            l => l.Contains($"Quest {questId} cost {total.ToString(CultureInfo.InvariantCulture)}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cost_ACallOutsideARequest_HasNoQuestRequestId()
    {
        var logger = (IAiCallLogger)_fixture.Services.GetService(typeof(IAiCallLogger))!;

        await logger.LogAsync(
            new AiCallRecord(AiPurposes.QuestGeneration, "v1", "m", 1, 1, 0.5m, TimeSpan.FromMilliseconds(1), AiCallOutcomes.Succeeded),
            CancellationToken.None);

        Assert.True(await _fixture.ScalarAsync<long>("""SELECT COUNT(*) FROM insights."AiCallLogs" WHERE "QuestRequestId" IS NULL AND "CostUsd" = 0.5""") >= 1);
        await _fixture.ExecuteAsync("""DELETE FROM insights."AiCallLogs" WHERE "CostUsd" = 0.5""");
    }
}
