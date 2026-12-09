using System.Net;
using System.Text;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Ai.Anthropic;

namespace NextGenMinds.UnitTests.Ai;

/// <summary>
/// Drives the real Anthropic caller against a local fake HTTP server (no internet, fake key) to prove that
/// timeouts and provider errors come back as failed attempts and never as exceptions.
/// </summary>
[Collection(ProviderEnvironmentGroup.Name)]
public sealed class AnthropicProviderFailureTests
{
    private const string FakeKey = "sk-test-not-a-real-key-123";

    private static readonly System.Text.Json.Nodes.JsonObject _schema = new() { ["type"] = "object" };

    [Fact]
    public async Task CallAsync_ProviderReturns500_FailsAsProviderErrorWithoutThrowing()
    {
        await using var server = FakeProvider.Start(_ => (500, "{\"type\":\"error\",\"error\":{\"type\":\"api_error\",\"message\":\"boom\"}}", TimeSpan.Zero));

        var result = await Call(server, timeoutSeconds: 30);

        Assert.True(result.IsFailure);
        Assert.Equal(AiCallOutcomes.ProviderError, result.Error.Call.Outcome);
        Assert.Equal(AiPurposes.QuestGeneration, result.Error.Call.Purpose);
        Assert.Equal("v1", result.Error.Call.PromptVersion);
        Assert.Equal("claude-haiku-5-5", result.Error.Call.Model);
        Assert.True(result.Error.Call.Latency >= TimeSpan.Zero);
    }

    [Fact]
    public async Task CallAsync_ProviderReturns401_FailsAsProviderErrorAndNeverEchoesTheKey()
    {
        await using var server = FakeProvider.Start(_ => (401, "{\"type\":\"error\",\"error\":{\"type\":\"authentication_error\",\"message\":\"bad key " + FakeKey + "\"}}", TimeSpan.Zero));

        var result = await Call(server, timeoutSeconds: 30);

        Assert.Equal(AiCallOutcomes.ProviderError, result.Error.Call.Outcome);
        Assert.DoesNotContain(FakeKey, result.Error.Reason, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeKey, result.Error.Call.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CallAsync_ProviderNeverAnswers_FailsAsTimeoutWithoutThrowing()
    {
        await using var server = FakeProvider.Start(_ => (200, "{}", TimeSpan.FromSeconds(30)));

        var result = await Call(server, timeoutSeconds: 1);

        Assert.True(result.IsFailure);
        Assert.Equal(AiCallOutcomes.Timeout, result.Error.Call.Outcome);
        Assert.InRange(result.Error.Call.Latency, TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task CallAsync_ProviderUnreachable_FailsAsProviderErrorWithoutThrowing()
    {
        var closedPort = FakeProvider.FreePort();

        using var _ = ProviderEnvironment.PointAt($"http://127.0.0.1:{closedPort}");
        var result = await Caller(30).CallAsync(
            AiPurposes.SafetyReview, "v1", "system", [new UserMessageParam { Content = "hi" }], _schema, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AiCallOutcomes.ProviderError, result.Error.Call.Outcome);
        Assert.Equal(AiPurposes.SafetyReview, result.Error.Call.Purpose);
    }

    [Fact]
    public async Task CallAsync_CallerCancels_IsNotReportedAsATimeout()
    {
        await using var server = FakeProvider.Start(_ => (200, "{}", TimeSpan.FromSeconds(30)));
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Call(server, timeoutSeconds: 60, cancel.Token));
    }

    [Theory]
    [InlineData("end_turn", AiCallOutcomes.Succeeded)]
    [InlineData("max_tokens", AiCallOutcomes.Truncated)]
    [InlineData("refusal", AiCallOutcomes.Refused)]
    public async Task CallAsync_ProviderAnswers_RecordsTokensCostAndOutcome(string stopReason, string expectedOutcome)
    {
        var reply = "{\"id\":\"msg_1\",\"type\":\"message\",\"role\":\"assistant\",\"model\":\"claude-haiku-5-5\","
            + "\"content\":[{\"type\":\"text\",\"text\":\"{}\"}],\"stop_reason\":\"" + stopReason + "\",\"stop_sequence\":null,"
            + "\"usage\":{\"input_tokens\":1000000,\"output_tokens\":2000000}}";
        await using var server = FakeProvider.Start(_ => (200, reply, TimeSpan.Zero));

        var result = await Call(server, timeoutSeconds: 30);

        var call = expectedOutcome == AiCallOutcomes.Succeeded ? result.Value.Call : result.Error.Call;
        Assert.Equal(expectedOutcome, call.Outcome);
        Assert.Equal(1_000_000, call.InputTokens);
        Assert.Equal(2_000_000, call.OutputTokens);
        Assert.Equal(1.10m, call.CostUsd); // 1M x $0.10 + 2M x $0.50
        Assert.Equal("claude-haiku-5-5", call.Model);
    }

    private static AnthropicStructuredCaller Caller(int timeoutSeconds) => new(
        Options.Create(new AnthropicOptions { ApiKey = FakeKey, TimeoutSeconds = timeoutSeconds }),
        TimeProvider.System);

    private static async Task<NextGenMinds.Api.Shared.Outcomes.Result<AiOutput<string>, AiFailure>> Call(
        FakeProvider server,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        using var _ = ProviderEnvironment.PointAt(server.BaseUrl);
        return await Caller(timeoutSeconds).CallAsync(
            AiPurposes.QuestGeneration,
            "v1",
            "system",
            [new UserMessageParam { Content = "hello" }],
            _schema,
            cancellationToken);
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProviderEnvironmentGroup
{
    public const string Name = "Anthropic provider environment";
}

/// <summary>Points the SDK at a local server for one test, then puts the previous value back.</summary>
internal sealed class ProviderEnvironment : IDisposable
{
    private const string Variable = "ANTHROPIC_BASE_URL";
    private readonly string? _previous = Environment.GetEnvironmentVariable(Variable);

    private ProviderEnvironment()
    {
    }

    public static ProviderEnvironment PointAt(string url)
    {
        var scope = new ProviderEnvironment();
        Environment.SetEnvironmentVariable(Variable, url);
        return scope;
    }

    public void Dispose() => Environment.SetEnvironmentVariable(Variable, _previous);
}

internal sealed class FakeProvider : IAsyncDisposable
{
    private readonly HttpListener _listener = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;

    private FakeProvider(Func<HttpListenerRequest, (int Status, string Body, TimeSpan Delay)> handler, int port)
    {
        BaseUrl = $"http://127.0.0.1:{port}";
        _listener.Prefixes.Add(BaseUrl + "/");
        _listener.Start();
        _loop = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                _ = Task.Run(async () =>
                {
                    var (status, body, delay) = handler(context.Request);
                    try
                    {
                        await Task.Delay(delay, _stop.Token);
                        var bytes = Encoding.UTF8.GetBytes(body);
                        context.Response.StatusCode = status;
                        context.Response.ContentType = "application/json";
                        await context.Response.OutputStream.WriteAsync(bytes, _stop.Token);
                        context.Response.Close();
                    }
                    catch (Exception ex) when (ex is OperationCanceledException or HttpListenerException or ObjectDisposedException)
                    {
                        // The test finished or the client hung up.
                    }
                });
            }
        });
    }

    public string BaseUrl { get; }

    public static FakeProvider Start(Func<HttpListenerRequest, (int Status, string Body, TimeSpan Delay)> handler) =>
        new(handler, FreePort());

    public static int FreePort()
    {
        using var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Close();
        await _loop;
        _stop.Dispose();
    }
}
