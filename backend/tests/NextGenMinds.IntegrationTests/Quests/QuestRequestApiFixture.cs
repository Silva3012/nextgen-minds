using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Portfolio;
using Npgsql;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>One PostgreSQL container, one Azurite container and API for Quest request and mission tests, with a movable clock, a scripted generator and captured logs.</summary>
public class QuestRequestApiFixture : IAsyncLifetime
{
    private const string _pin = "2486";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    private readonly AzuriteFixture _azurite = new();

    private WebApplicationFactory<Program> _factory = null!;

    internal MutableTimeProvider Clock { get; } = new();

    internal ScriptedQuestGenerator Generator { get; } = new();

    internal CapturingLoggerProvider Logs { get; } = new();

    internal string BlobConnectionString => _azurite.ConnectionString;

    internal string ConnectionString => _postgres.GetConnectionString();

    internal IServiceProvider Services => _factory.Services;

    /// <summary>Extra configuration for the API (for example low rate limits). Empty here; a derived fixture overrides it.</summary>
    protected virtual IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>();

    /// <summary>
    /// Sent as <c>X-Forwarded-For</c> by every client this fixture creates, when set. With <c>Proxy:TrustForwardedFor</c> on, it
    /// gives a test its own client address, so rate-limit tests do not eat each other's allowance.
    /// </summary>
    internal string? ClientAddress { get; set; }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _azurite.InitializeAsync());
        _factory = AuthTestFactory.Create(ConnectionString).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Blob", _azurite.ConnectionString);
            foreach (var (key, value) in Settings)
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
                services.Replace(ServiceDescriptor.Singleton<IQuestGenerator>(Generator));
            });
            builder.ConfigureLogging(logging => logging.AddProvider(Logs));
        });
        _factory.CreateClient().Dispose(); // starts the host, which applies the migrations
    }

    public virtual async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
        await _azurite.DisposeAsync();
    }

    internal CookieClient CreateClient()
    {
        var client = new CookieClient(_factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false }));
        if (ClientAddress is { } address)
        {
            client.Headers["X-Forwarded-For"] = address;
        }

        return client;
    }

    /// <summary>A parent who has just signed up (adult cookie only).</summary>
    internal async Task<(CookieClient Client, string Email, string Password)> SignUpParentAsync()
    {
        var client = CreateClient();
        var email = $"parent-{Guid.NewGuid():N}@example.com";
        const string password = "correct horse battery";
        (await client.PostAsync("/auth/signup", new { name = "Parent", email, password, consent = true })).EnsureSuccessStatusCode();
        return (client, email, password);
    }

    /// <summary>A new family with one child logged in on top of the parent.</summary>
    internal async Task<ChildLogin> NewChildAsync(string name = "Sipho")
    {
        var (client, email, password) = await SignUpParentAsync();
        var childId = await ChildSessionApiFixture.AddChildAsync(client, name, _pin);
        (await client.PostAsync("/auth/child-session", new { childId, pin = _pin })).EnsureSuccessStatusCode();
        return new ChildLogin(client, childId, name, email, password);
    }

    /// <summary>The child asks for a project, sends it, and a parent approves it. Returns the Quest id and the child's assignment id.</summary>
    internal async Task<(Guid QuestId, Guid AssignmentId)> NewAssignmentAsync(ChildLogin child)
    {
        var response = await child.Client.PostAsync("/quest-requests", ValidBody(["football", "music"]));
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var id = (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
        var done = await WaitUntilFinishedAsync(child.Client, id);
        var questId = done.GetProperty("questId").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await child.Client.PostAsync($"/quests/{questId}/send")).StatusCode);

        var parent = CreateClient();
        (await parent.PostAsync("/auth/signin", new { email = child.Email, password = child.Password })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await parent.PostAsync($"/approvals/{questId}/approve")).StatusCode);

        var lookup = await child.Client.GetAsync($"/assignments/by-quest/{questId}");
        Assert.Equal(HttpStatusCode.OK, lookup.StatusCode);
        return (questId, (await CookieClient.ReadAsync(lookup)).GetProperty("assignmentId").GetGuid());
    }

    /// <summary>Another child in the same family as <paramref name="parent"/>, logged in on a fresh browser.</summary>
    internal async Task<ChildLogin> SiblingAsync(ChildLogin parent, string name)
    {
        var client = CreateClient();
        (await client.PostAsync("/auth/signin", new { email = parent.Email, password = parent.Password })).EnsureSuccessStatusCode();
        var childId = await ChildSessionApiFixture.AddChildAsync(client, name, _pin);
        (await client.PostAsync("/auth/child-session", new { childId, pin = _pin })).EnsureSuccessStatusCode();
        return new ChildLogin(client, childId, name, parent.Email, parent.Password);
    }

    /// <summary>A new browser for the same child, for after the test moved the clock past the cookies' lifetime.</summary>
    internal async Task<CookieClient> LogInAgainAsync(ChildLogin login)
    {
        var client = CreateClient();
        (await client.PostAsync("/auth/signin", new { email = login.Email, password = login.Password })).EnsureSuccessStatusCode();
        (await client.PostAsync("/auth/child-session", new { childId = login.ChildId, pin = _pin })).EnsureSuccessStatusCode();
        return client;
    }

    internal static object ValidBody(string[]? interests = null, string? noticed = null, int sessions = 6, int minutes = 45) =>
        new { interests = interests ?? ["football"], noticed, sessions, minutesPerSession = minutes };

    /// <summary>Polls the request until it is Ready or Failed and returns the last body.</summary>
    internal static async Task<JsonElement> WaitUntilFinishedAsync(CookieClient client, Guid id)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (true)
        {
            var response = await client.GetAsync($"/quest-requests/{id}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await CookieClient.ReadAsync(response);
            var status = body.GetProperty("status").GetString();
            if (status is "Ready" or "Failed")
            {
                return body;
            }

            Assert.True(DateTimeOffset.UtcNow < deadline, $"The request was still {status} after 30 seconds.");
            await Task.Delay(50);
        }
    }

    /// <summary>Waits for the worker to finish everything earlier tests queued, then clears the generator script and what it saw.</summary>
    internal async Task StartCleanAsync()
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(60);
        while (await ScalarAsync<long>("""SELECT COUNT(*) FROM quests."QuestRequests" WHERE "Status" IN ('Queued', 'Generating')""") > 0)
        {
            Assert.True(DateTimeOffset.UtcNow < deadline, "Earlier requests never finished.");
            await Task.Delay(50);
        }

        Generator.Reset();
    }

    internal async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var source = NpgsqlDataSource.Create(ConnectionString);
        var value = await source.CreateCommand(sql).ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }

    internal async Task ExecuteAsync(string sql)
    {
        await using var source = NpgsqlDataSource.Create(ConnectionString);
        await source.CreateCommand(sql).ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Turns a stored Quest into a real schema v1 row, like every Quest made before S3.3: SchemaVersion 1, no
    /// coachQuestion on any mission. (New Quests are always v2; generation rejects a v1 draft.)
    /// </summary>
    internal async Task MakeSchemaV1Async(Guid questId)
    {
        const string sql = """
            UPDATE quests."Quests"
            SET "SchemaVersion" = 1,
                "Content" = jsonb_set(
                    jsonb_set("Content", '{schemaVersion}', '1'::jsonb),
                    '{missions}',
                    (SELECT jsonb_agg(mission - 'coachQuestion' ORDER BY position)
                     FROM jsonb_array_elements("Content" -> 'missions') WITH ORDINALITY AS item(mission, position)))
            WHERE "Id" = @id
            """;
        await using var source = NpgsqlDataSource.Create(ConnectionString);
        await using var command = source.CreateCommand(sql);
        command.Parameters.AddWithValue("id", questId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }

    internal sealed record ChildLogin(CookieClient Client, Guid ChildId, string Name, string Email, string Password);
}
