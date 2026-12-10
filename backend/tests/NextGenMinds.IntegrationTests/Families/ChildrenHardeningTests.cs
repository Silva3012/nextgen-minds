using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class ChildrenHardeningTests(ChildrenApiFixture fixture) : IClassFixture<ChildrenApiFixture>
{
    [Fact]
    public async Task Children_WithoutSession_Return401NotARedirect()
    {
        using var client = fixture.Factory.WithWebHostBuilder(_ => { })
            .CreateClient(new() { AllowAutoRedirect = false });

        foreach (var response in new[]
                 {
                     await client.GetAsync("/children", CancellationToken.None),
                     await client.PostAsJsonAsync("/children", new { displayName = "A", avatar = "create", ageBand = "9-10", pin = "2486" }, CancellationToken.None),
                 })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Null(response.Headers.Location);
            Assert.DoesNotContain("text/html", response.Content.Headers.ContentType?.MediaType ?? "", StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task AddChild_RejectedAndAccepted_NeverLogsNameOrPin()
    {
        var sink = new ConcurrentQueue<string>();
        using var factory = fixture.Factory.WithWebHostBuilder(b => b.ConfigureLogging(l =>
        {
            l.SetMinimumLevel(LogLevel.Trace);
            l.AddProvider(new CapturingProvider(sink));
        }));
        using var client = factory.CreateClient();
        (await client.PostAsJsonAsync(
            "/auth/signup",
            new { name = "Parent", email = $"p-{Guid.NewGuid():N}@example.com", password = "correct horse battery", consent = true },
            CancellationToken.None)).EnsureSuccessStatusCode();

        await client.PostAsJsonAsync("/children", new { displayName = "Zanele-Marker", avatar = "build", ageBand = "11-12", pin = "7391" }, CancellationToken.None);
        await client.PostAsJsonAsync("/children", new { displayName = "zanele-marker", avatar = "build", ageBand = "11-12", pin = "7391" }, CancellationToken.None);
        await client.PostAsJsonAsync("/children", new { displayName = "Easy-Marker", avatar = "build", ageBand = "11-12", pin = "1234" }, CancellationToken.None);

        var logs = string.Join('\n', sink);
        Assert.NotEmpty(sink);
        Assert.DoesNotContain("marker", logs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("7391", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("1234", logs, StringComparison.Ordinal);
    }

    private sealed class CapturingProvider(ConcurrentQueue<string> sink) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(sink);

        public void Dispose()
        {
        }
    }

    private sealed class CapturingLogger(ConcurrentQueue<string> sink) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            sink.Enqueue(formatter(state, exception));
            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (var pair in pairs)
                {
                    sink.Enqueue($"{pair.Key}={pair.Value}");
                }
            }
        }
    }
}
