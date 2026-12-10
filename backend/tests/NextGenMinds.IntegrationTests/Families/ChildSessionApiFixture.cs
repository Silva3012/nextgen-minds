using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Families;

/// <summary>One PostgreSQL container and API for the child-session tests, with a movable clock and captured logs.</summary>
public sealed class ChildSessionApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    private WebApplicationFactory<Program> _factory = null!;

    internal MutableTimeProvider Clock { get; } = new();

    internal CapturingLoggerProvider Logs { get; } = new();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _factory = AuthTestFactory.Create(_postgres.GetConnectionString()).WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));
            builder.ConfigureLogging(logging => logging.AddProvider(Logs));
        });
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    internal CookieClient CreateClient() =>
        new(_factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false }));

    /// <summary>A parent who has just signed up (so holds the adult cookie), with their email and password.</summary>
    internal async Task<(CookieClient Client, string Email, string Password)> SignUpParentAsync()
    {
        var client = CreateClient();
        var email = $"parent-{Guid.NewGuid():N}@example.com";
        const string password = "correct horse battery";
        var response = await client.PostAsync("/auth/signup", new { name = "Parent", email, password, consent = true });
        response.EnsureSuccessStatusCode();
        return (client, email, password);
    }

    /// <summary>Forces a child's lock columns directly in the database, to reproduce states the API alone cannot reach.</summary>
    internal async Task SetPinStateAsync(Guid childId, int failedAttempts)
    {
        var result = await _postgres.ExecScriptAsync(
            $"""UPDATE families."Children" SET "FailedPinAttempts" = {failedAttempts}, "PinLockedUntil" = NULL WHERE "Id" = '{childId}';""");
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(result.Stderr);
        }
    }

    /// <summary>Adds a child through the API and returns their id.</summary>
    internal static async Task<Guid> AddChildAsync(CookieClient client, string name = "Sipho", string pin = "2486")
    {
        var response = await client.PostAsync(
            "/children",
            new { displayName = name, avatar = "create", ageBand = "9-10", pin });
        response.EnsureSuccessStatusCode();
        return (await CookieClient.ReadAsync(response)).GetProperty("id").GetGuid();
    }
}
