using Microsoft.AspNetCore.Mvc.Testing;
using NextGenMinds.IntegrationTests.Families;
using Npgsql;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>Requests that were Queued or Generating when the API stopped are picked up again when it starts.</summary>
public sealed class QuestRequeueTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var source = NpgsqlDataSource.Create(_postgres.GetConnectionString());
        var value = await source.CreateCommand(sql).ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }

    private async Task InsertRequestAsync(Guid id, string status)
    {
        // The family must exist: a Quest is never saved for a family that is gone (FamilyMustExistInterceptor).
        await using var source = NpgsqlDataSource.Create(_postgres.GetConnectionString());
        await source.CreateCommand(
            $"""
            WITH family AS (INSERT INTO families."Families" ("Id","CreatedAt") VALUES (gen_random_uuid(), now()) RETURNING "Id")
            INSERT INTO quests."QuestRequests" ("Id","FamilyId","ChildId","Interests","NoticedText","UsedFreeText","Sessions","MinutesPerSession","Status","FailureCode","QuestId","CreatedAt","UpdatedAt")
            SELECT '{id}', "Id", gen_random_uuid(), ARRAY['space'], NULL, false, 6, 45, '{status}', NULL, NULL, now(), now() FROM family;
            """).ExecuteNonQueryAsync();
    }

    private async Task<string?> StatusAsync(Guid id) =>
        await ScalarAsync<string>($"""SELECT "Status" FROM quests."QuestRequests" WHERE "Id" = '{id}'""");

    [Fact]
    public async Task Start_QueuedAndGeneratingRequestsLeftBehind_AreMadeIntoQuests()
    {
        var queued = Guid.NewGuid();
        var generating = Guid.NewGuid();
        var ready = Guid.NewGuid();

        // First run: only to create the schema; it has no unfinished work.
        using (var first = AuthTestFactory.Create(_postgres.GetConnectionString()))
        {
            first.CreateClient().Dispose();
        }

        await InsertRequestAsync(queued, "Queued");
        await InsertRequestAsync(generating, "Generating");
        await InsertRequestAsync(ready, "Ready");

        using var second = AuthTestFactory.Create(_postgres.GetConnectionString());
        second.CreateClient().Dispose();

        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (await StatusAsync(queued) != "Ready" || await StatusAsync(generating) != "Ready")
        {
            Assert.True(DateTimeOffset.UtcNow < deadline, "The unfinished requests were not picked up.");
            await Task.Delay(100);
        }

        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "QuestRequestId" = '{queued}'"""));
        Assert.Equal(1L, await ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "QuestRequestId" = '{generating}'"""));
        // A request that was already Ready is left alone: no second Quest.
        Assert.Equal(0L, await ScalarAsync<long>($"""SELECT COUNT(*) FROM quests."Quests" WHERE "QuestRequestId" = '{ready}'"""));
    }
}
