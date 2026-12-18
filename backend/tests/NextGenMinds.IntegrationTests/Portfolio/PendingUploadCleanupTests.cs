using System.Net;
using Azure.Storage.Blobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Portfolio;

/// <summary>D-030: the sweeper removes Pending uploads older than an hour (file, then row) and nothing else. Own database, so counts are exact.</summary>
public sealed class PendingUploadCleanupTests(QuestRequestApiFixture fixture) : IClassFixture<QuestRequestApiFixture>, IAsyncLifetime
{
    private readonly QuestRequestApiFixture _fixture = fixture;
    private readonly EvidenceClient _evidence = new(fixture);

    public async Task InitializeAsync()
    {
        await _fixture.StartCleanAsync();
        _fixture.Clock.CatchUpWithSystemClock();
        // Rows left by other tests of this class would blur the counts.
        await _fixture.ExecuteAsync("""DELETE FROM portfolio."Evidence" """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<(QuestRequestApiFixture.ChildLogin Child, Guid AssignmentId, string Key, Guid FamilyId)> StartAsync()
    {
        var child = await _fixture.NewChildAsync();
        var (_, assignmentId) = await _fixture.NewAssignmentAsync(child);
        var response = await child.Client.GetAsync($"/assignments/{assignmentId}");
        var key = (await CookieClient.ReadAsync(response)).GetProperty("missions")[0].GetProperty("key").GetString()!;
        var familyId = await _fixture.ScalarAsync<Guid>($"""SELECT "FamilyId" FROM missions."QuestAssignments" WHERE "Id" = '{assignmentId}'""");
        return (child, assignmentId, key, familyId);
    }

    private BlobClient BlobOf(Guid familyId, Guid assignmentId, Guid evidenceId) =>
        new BlobServiceClient(_fixture.BlobConnectionString)
            .GetBlobContainerClient("evidence")
            .GetBlobClient($"{familyId:D}/{assignmentId:D}/{evidenceId:D}");

    /// <summary>A link given out. With <paramref name="uploadFile"/> the file is in storage too. Never confirmed.</summary>
    private async Task<Guid> PendingAsync(QuestRequestApiFixture.ChildLogin child, Guid assignmentId, string key, bool uploadFile)
    {
        var requested = await _evidence.RequestUploadAsync(child.Client, assignmentId, key, sizeBytes: 1500);
        Assert.Equal(HttpStatusCode.Created, requested.StatusCode);
        var upload = await CookieClient.ReadAsync(requested);
        if (uploadFile)
        {
            Assert.Equal(HttpStatusCode.Created, (await EvidenceClient.PutAsync(upload, EvidenceClient.Bytes(1500))).StatusCode);
        }

        return upload.GetProperty("evidenceId").GetGuid();
    }

    private Task AgeAsync(Guid evidenceId, TimeSpan age) =>
        _fixture.ExecuteAsync(
            $"""UPDATE portfolio."Evidence" SET "CreatedAt" = '{(_fixture.Clock.GetUtcNow() - age):O}' WHERE "Id" = '{evidenceId}'""");

    private Task<long> RowsAsync(params Guid[] ids) =>
        _fixture.ScalarAsync<long>(
            $"""SELECT COUNT(*) FROM portfolio."Evidence" WHERE "Id" IN ({string.Join(',', ids.Select(id => $"'{id}'"))})""");

    private async Task<int> SweepAsync()
    {
        await using var scope = _fixture.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PendingUploadCleanup>().RunAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Sweep_StalePendingWithAndWithoutAFile_DeletesTheBlobAndTheRow()
    {
        var (child, assignmentId, key, familyId) = await StartAsync();
        var withFile = await PendingAsync(child, assignmentId, key, uploadFile: true);
        var withoutFile = await PendingAsync(child, assignmentId, key, uploadFile: false);
        await AgeAsync(withFile, TimeSpan.FromMinutes(61));
        await AgeAsync(withoutFile, TimeSpan.FromHours(5));
        Assert.True(await BlobOf(familyId, assignmentId, withFile).ExistsAsync());

        var removed = await SweepAsync();

        Assert.Equal(2, removed);
        Assert.Equal(0L, await RowsAsync(withFile, withoutFile));
        Assert.False(await BlobOf(familyId, assignmentId, withFile).ExistsAsync());
    }

    [Fact]
    public async Task Sweep_FreshPendingAndReadyEvidence_AreKept()
    {
        var (child, assignmentId, key, familyId) = await StartAsync();
        var fresh = await PendingAsync(child, assignmentId, key, uploadFile: true);
        await AgeAsync(fresh, TimeSpan.FromMinutes(59));
        var ready = await _evidence.AddAsync(child.Client, assignmentId, key);
        await AgeAsync(ready, TimeSpan.FromDays(30)); // old, but confirmed: it is the child's work
        var stale = await PendingAsync(child, assignmentId, key, uploadFile: false);
        await AgeAsync(stale, TimeSpan.FromHours(2));

        var removed = await SweepAsync();

        Assert.Equal(1, removed);
        Assert.Equal(2L, await RowsAsync(fresh, ready));
        Assert.Equal(0L, await RowsAsync(stale));
        Assert.True(await BlobOf(familyId, assignmentId, fresh).ExistsAsync());
        Assert.True(await BlobOf(familyId, assignmentId, ready).ExistsAsync());
    }

    [Fact]
    public async Task Sweep_NothingStale_RemovesNothing()
    {
        var (child, assignmentId, key, _) = await StartAsync();
        var fresh = await PendingAsync(child, assignmentId, key, uploadFile: false);

        Assert.Equal(0, await SweepAsync());
        Assert.Equal(1L, await RowsAsync(fresh));
    }

    [Fact]
    public async Task Sweep_TwoRunsAtOnce_RemoveEachUploadOnceWithoutError()
    {
        var (child, assignmentId, key, familyId) = await StartAsync();
        var ids = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            var id = await PendingAsync(child, assignmentId, key, uploadFile: true);
            await AgeAsync(id, TimeSpan.FromHours(3));
            ids.Add(id);
        }

        var runs = await Task.WhenAll(SweepAsync(), SweepAsync());

        Assert.Equal(3, runs.Sum());
        Assert.Equal(0L, await RowsAsync([.. ids]));
        foreach (var id in ids)
        {
            Assert.False(await BlobOf(familyId, assignmentId, id).ExistsAsync());
        }
    }

    [Fact]
    public async Task Confirm_AfterTheSweep_Returns404AndTheChildCanStartAgain()
    {
        var (child, assignmentId, key, _) = await StartAsync();
        var id = await PendingAsync(child, assignmentId, key, uploadFile: true);
        await AgeAsync(id, TimeSpan.FromHours(2));
        await SweepAsync();

        var confirmed = await EvidenceClient.ConfirmAsync(child.Client, id);

        Assert.Equal(HttpStatusCode.NotFound, confirmed.StatusCode);
        Assert.NotEqual(Guid.Empty, await _evidence.AddAsync(child.Client, assignmentId, key));
    }

    [Fact]
    public void TheSweeperIsRegisteredOnceAsAHostedService()
    {
        var sweepers = _fixture.Services.GetServices<IHostedService>().OfType<PendingUploadSweeper>().ToList();

        Assert.Single(sweepers);
    }
}
