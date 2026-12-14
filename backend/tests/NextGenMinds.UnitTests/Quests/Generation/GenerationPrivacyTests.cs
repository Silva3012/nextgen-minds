using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.UnitTests.Quests.Generation;

/// <summary>Domain rules 6 and 8: nothing about a child, a prompt, a Quest or a key reaches the AI call log.</summary>
public sealed class GenerationPrivacyTests : IDisposable
{
    private const string FakeKey = "sk-test-not-a-real-key-123";

    private readonly CapturingLoggerProvider _logs = new();

    public void Dispose() => _logs.Dispose();

    [Fact]
    public void QuestRequest_Shape_HasOnlyInterestsSessionsMinutesAndAgeBand()
    {
        var names = typeof(QuestRequest)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(["AgeBand", "Interests", "MinutesPerSession", "Sessions"], names);
    }

    private static string WithInterests(string questJson, params string[] interests)
    {
        var quest = JsonNode.Parse(questJson)!.AsObject();
        quest["interests"] = new JsonArray([.. interests.Select(interest => (JsonNode)JsonValue.Create(interest))]);
        return quest.ToJsonString();
    }

    [Fact]
    public void AiCallRecord_Shape_HoldsOnlyTheLoggedFieldsAndNoFreeText()
    {
        var properties = typeof(AiCallRecord).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        Assert.Equal(
            ["CostUsd", "InputTokens", "Latency", "Model", "Outcome", "OutputTokens", "PromptVersion", "Purpose", "RejectionCodes"],
            properties.Select(property => property.Name).Order(StringComparer.Ordinal).ToList());
    }

    [Fact]
    public async Task GenerateAsync_FullRunWithRetryTimeoutAndUnsafe_LogsNoPromptQuestTextOrKey()
    {
        var valid = WithInterests(QuestFixtures.Json("juice-lab-v2.json"), "football", "music");
        var invalid = Broken(valid);
        var title = JsonNode.Parse(valid)!["title"]!.GetValue<string>();
        var generator = new FakeQuestGenerator(
            FakeQuestGenerator.Draft(invalid),
            FakeQuestGenerator.Failed(),
            FakeQuestGenerator.Draft(valid));
        var reviewer = FakeSafetyReviewer.With(new SafetyVerdict(false, ["Contains something unsafe."]));
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(_logs).SetMinimumLevel(LogLevel.Trace));
        var pipeline = new QuestGenerationPipeline(
            generator,
            reviewer,
            QuestFixtures.Validator(),
            new RequestFidelityCheck(),
            new LoggerAiCallLogger(factory.CreateLogger<LoggerAiCallLogger>()),
            QuestFixtures.Data,
            QuestFixtures.DefaultOptions,
            factory.CreateLogger<QuestGenerationPipeline>());

        await pipeline.GenerateAsync(new QuestRequest(["football", "music"], 6, 45), CancellationToken.None);

        var lines = _logs.Lines;
        var aiLines = lines.Where(line => line.Contains("AI call", StringComparison.Ordinal)).ToList();
        Assert.Equal(4, aiLines.Count); // rejected, timeout, valid, unsafe review: one entry per model call
        foreach (var line in lines)
        {
            Assert.DoesNotContain(FakeKey, line, StringComparison.Ordinal);
            Assert.DoesNotContain(title, line, StringComparison.Ordinal);
            Assert.DoesNotContain("football", line, StringComparison.Ordinal);
            Assert.DoesNotContain("\"missions\"", line, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Log_OneCall_WritesAllEightFieldsAsStructuredValues()
    {
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(_logs));
        var logger = new LoggerAiCallLogger(factory.CreateLogger<LoggerAiCallLogger>());

        await logger.LogAsync(new AiCallRecord("questGeneration", "v1", "claude-haiku-5-5", 1200, 3400, 0.00182m, TimeSpan.FromMilliseconds(2500), "timeout"), CancellationToken.None);

        var line = Assert.Single(_logs.Lines);
        foreach (var expected in new[] { "questGeneration", "v1", "claude-haiku-5-5", "1200", "3400", "0.00182", "2500", "timeout" })
        {
            Assert.Contains(expected, line, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Log_RejectedCall_WritesTheRejectionCodesAndNothingElseAboutTheDraft()
    {
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(_logs));
        var logger = new LoggerAiCallLogger(factory.CreateLogger<LoggerAiCallLogger>());

        await logger.LogAsync(
            new AiCallRecord("quest-generation", "v1", "m", 1, 2, 0.001m, TimeSpan.FromMilliseconds(5), "rejected")
            {
                RejectionCodes = ["time.sessionsExceeded", "request.sessionsChanged"],
            },
            CancellationToken.None);

        var line = Assert.Single(_logs.Lines);
        Assert.Contains("time.sessionsExceeded, request.sessionsChanged", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenerateAsync_SafetyReviewFails_TheFailedReviewCallIsLogged()
    {
        var calls = new RecordingCallLogger();
        var generator = new FakeQuestGenerator(FakeQuestGenerator.Draft(WithInterests(QuestFixtures.Json("juice-lab-v2.json"), "football")));
        var pipeline = new QuestGenerationPipeline(
            generator,
            FakeSafetyReviewer.Failing(),
            QuestFixtures.Validator(),
            new RequestFidelityCheck(),
            calls,
            QuestFixtures.Data,
            QuestFixtures.DefaultOptions,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<QuestGenerationPipeline>.Instance);

        await pipeline.GenerateAsync(new QuestRequest(["football"], 6, 45), CancellationToken.None);

        Assert.Equal(
            [(AiPurposes.QuestGeneration, AiCallOutcomes.Succeeded), (AiPurposes.SafetyReview, AiCallOutcomes.ProviderError)],
            calls.Calls.Select(call => (call.Purpose, call.Outcome)).ToList());
    }

    private static string Broken(string validJson)
    {
        var quest = JsonNode.Parse(validJson)!.AsObject();
        quest["missions"]!.AsArray().RemoveAt(quest["missions"]!.AsArray().Count - 1);
        return quest.ToJsonString();
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        public List<string> Lines { get; } = [];

        public ILogger CreateLogger(string categoryName) => new Capture(Lines);

        public void Dispose()
        {
        }

        private sealed class Capture(List<string> lines) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                // The rendered message plus every structured value, so a hidden property cannot carry text either.
                var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                    ? string.Join(' ', pairs.Select(pair => $"{pair.Key}={pair.Value}"))
                    : string.Empty;
                lines.Add($"{formatter(state, exception)} | {values} | {exception}");
            }
        }
    }
}
