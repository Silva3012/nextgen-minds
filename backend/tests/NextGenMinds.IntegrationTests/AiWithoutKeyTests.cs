using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Shared.Ai;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests;

/// <summary>S0.3: the API boots with no Anthropic key (CI, tests), and the pipeline degrades to a failed result.</summary>
public sealed class AiWithoutKeyTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task Boot_NoApiKey_StartsAndPipelineFailsCleanlyWithProviderFailed()
    {
        Assert.True(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("Ai__Anthropic__ApiKey")), "Run this test without a key.");
        using var factory = HealthTestFactory.Create(_postgres.GetConnectionString());
        using var client = factory.CreateClient(); // forces the host to start, which runs ValidateOnStart

        var pipeline = factory.Services.GetRequiredService<IQuestGenerationPipeline>();
        Assert.NotNull(factory.Services.GetRequiredService<IQuestGenerator>());
        Assert.NotNull(factory.Services.GetRequiredService<ISafetyReviewer>());
        var result = await pipeline.GenerateAsync(new QuestRequest(["football"], 6, 45), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestGenerationErrorCodes.ProviderFailed, result.Error.Code);
    }
}
