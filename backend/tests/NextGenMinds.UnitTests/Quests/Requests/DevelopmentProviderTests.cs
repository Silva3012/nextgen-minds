using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Generation.Development;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.UnitTests.Quests.Requests;

public sealed class DevelopmentProviderTests
{
    public static TheoryData<string, int, int> EverySampleAndSize()
    {
        var data = new TheoryData<string, int, int>();
        foreach (var sample in DevelopmentSamples.All)
        {
            foreach (var (sessions, minutes) in new[] { (3, 15), (6, 45), (10, 90), (4, 31) })
            {
                data.Add(sample.Keywords[0], sessions, minutes);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EverySampleAndSize))]
    public async Task Pipeline_FakeProvider_ReturnsASampleThatPassesEveryCheckForAnyAllowedRequest(string interest, int sessions, int minutes)
    {
        var pipeline = new QuestGenerationPipeline(
            new DevelopmentQuestGenerator(),
            new DevelopmentSafetyReviewer(),
            QuestFixtures.Validator(),
            new RequestFidelityCheck(),
            new RecordingCallLoggerStub(),
            QuestFixtures.Data,
            QuestFixtures.DefaultOptions,
            NullLogger<QuestGenerationPipeline>.Instance);

        var result = await pipeline.GenerateAsync(new QuestRequest([interest, "the sugar in my cereal"], sessions, minutes), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Reasons) : string.Empty);
        Assert.Equal(sessions, result.Value.Sessions);
        Assert.Equal([interest, "the sugar in my cereal"], result.Value.Interests);
    }

    [Theory]
    [MemberData(nameof(EverySampleAndSize))]
    public void Validate_FakeSampleJson_IsSchemaV2WithAGoodCoachQuestionOnEveryMission(string interest, int sessions, int minutes)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(
            DevelopmentQuestFactory.Create(new QuestDraftRequest([interest], sessions, minutes, "9-12", "en", new Dictionary<string, string>(), null)),
            NextGenMinds.Api.Modules.Quests.Validation.QuestJson.Options);

        var result = QuestFixtures.Validator().Validate(json);

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Select(e => $"{e.Code} {e.Path}")) : string.Empty);
        Assert.Equal(2, result.Value.SchemaVersion);
        Assert.All(result.Value.Missions, m => Assert.False(string.IsNullOrWhiteSpace(m.CoachQuestion)));
    }

    [Theory]
    [InlineData("Football", "Goal Machine")]
    [InlineData("Netball", "Goal Machine")]
    [InlineData("Cricket", "Goal Machine")]
    [InlineData("Birds", "Bird Caf")]
    [InlineData("Animals", "Bird Caf")]
    [InlineData("Space", "Mars Rover Lab")]
    [InlineData("Robots", "Mars Rover Lab")]
    [InlineData("Inventions", "Mars Rover Lab")]
    [InlineData("Food", "Juice Lab")]
    public void Create_InterestMatchesASample_UsesThatSample(string interest, string titleStart)
    {
        var quest = DevelopmentQuestFactory.Create(Draft([interest]));

        Assert.StartsWith(titleStart, quest.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_InterestsMatchSeveralSamples_UsesTheOneWithMostMatches()
    {
        var quest = DevelopmentQuestFactory.Create(Draft(["Music", "Space", "Robots"]));

        Assert.StartsWith("Mars Rover Lab", quest.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_NoInterestMatches_IsRepeatableForTheSameRequest()
    {
        var first = DevelopmentQuestFactory.Create(Draft(["how ants find sugar"]));
        var second = DevelopmentQuestFactory.Create(Draft(["how ants find sugar"]));

        Assert.Equal(first.Title, second.Title);
    }

    [Fact]
    public void Create_NoInterestMatches_SpreadsAcrossSamples()
    {
        var titles = Enumerable.Range(0, 40)
            .Select(i => DevelopmentQuestFactory.Create(Draft([$"my own idea {i}"])).Title)
            .Distinct()
            .Count();

        Assert.True(titles > 1);
    }

    private static QuestDraftRequest Draft(IReadOnlyList<string> interests) =>
        new(interests, 6, 45, "9-12", "en", new Dictionary<string, string>(), null);

    [Fact]
    public async Task GenerateAsync_Fake_RecordsAFreeCallThatHasNoPromptOrReply()
    {
        var reply = await new DevelopmentQuestGenerator().GenerateAsync(
            new QuestDraftRequest(["Music"], 6, 45, "9-12", "en", new Dictionary<string, string>(), null),
            CancellationToken.None);

        Assert.Equal(0m, reply.Value.Call.CostUsd);
        Assert.Equal(DevelopmentQuestGenerator.ModelName, reply.Value.Call.Model);
    }

    private static IConfiguration Config(string? provider) =>
        new ConfigurationBuilder().AddInMemoryCollection(provider is null ? [] : new Dictionary<string, string?> { [AiProviderNames.ConfigKey] = provider }).Build();

    [Theory]
    [InlineData("Staging")]
    [InlineData("Production")]
    public void AddQuestAiProvider_FakeOutsideDevelopment_FailsAtStartUp(string environment)
    {
        var host = new StubEnvironment(environment);

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddQuestAiProvider(Config("Fake"), host));
    }

    [Fact]
    public void AddQuestAiProvider_FakeInDevelopment_RegistersTheDevelopmentGenerator()
    {
        var services = new ServiceCollection().AddQuestAiProvider(Config("Fake"), new StubEnvironment(Environments.Development));

        using var provider = services.BuildServiceProvider();
        Assert.IsType<DevelopmentQuestGenerator>(provider.GetRequiredService<IQuestGenerator>());
        Assert.IsType<DevelopmentSafetyReviewer>(provider.GetRequiredService<ISafetyReviewer>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Anthropic")]
    public void AddQuestAiProvider_NothingOrAnthropicInStaging_RegistersTheRealGenerator(string? setting)
    {
        var services = new ServiceCollection().AddQuestAiProvider(Config(setting), new StubEnvironment("Staging"));

        using var provider = services.BuildServiceProvider();
        Assert.IsNotType<DevelopmentQuestGenerator>(provider.GetRequiredService<IQuestGenerator>());
    }

    [Fact]
    public void AddQuestAiProvider_UnknownName_FailsAtStartUp() =>
        Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddQuestAiProvider(Config("Gpt"), new StubEnvironment(Environments.Development)));

    private sealed class RecordingCallLoggerStub : IAiCallLogger
    {
        public Task LogAsync(AiCallRecord call, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class StubEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "test";

        public string ContentRootPath { get; set; } = ".";

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
