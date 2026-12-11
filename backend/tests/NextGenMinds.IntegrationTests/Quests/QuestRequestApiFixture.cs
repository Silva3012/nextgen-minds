using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.IntegrationTests.Families;
using Npgsql;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>One PostgreSQL container and API for Quest request tests, with a movable clock and a scripted generator.</summary>
public sealed class QuestRequestApiFixture : IAsyncLifetime
{
    private const string _pin = "2486";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    private WebApplicationFactory<Program> _factory = null!;

    internal MutableTimeProvider Clock { get; } = new();

    internal ScriptedQuestGenerator Generator { get; } = new();

    internal string ConnectionString => _postgres.GetConnectionString();

    internal IServiceProvider Services => _factory.Services;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _factory = AuthTestFactory.Create(ConnectionString).WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
                services.Replace(ServiceDescriptor.Singleton<IQuestGenerator>(Generator));
            }));
        _factory.CreateClient().Dispose(); // starts the host, which applies the migrations
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    internal CookieClient CreateClient() =>
        new(_factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false }));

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

    internal sealed record ChildLogin(CookieClient Client, Guid ChildId, string Name, string Email, string Password);
}
