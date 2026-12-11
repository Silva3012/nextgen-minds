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
    [Theory]
    [InlineData(6, 45)]
    [InlineData(3, 15)]
    [InlineData(10, 90)]
    [InlineData(4, 31)]
    public async Task Pipeline_FakeProvider_ReturnsAQuestThatPassesEveryCheckForAnyAllowedRequest(int sessions, int minutes)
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

        var result = await pipeline.GenerateAsync(new QuestRequest(["Football", "how ants find sugar"], sessions, minutes), CancellationToken.None);

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Reasons) : string.Empty);
        Assert.Equal(sessions, result.Value.Sessions);
        Assert.Equal(["Football", "how ants find sugar"], result.Value.Interests);
    }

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
