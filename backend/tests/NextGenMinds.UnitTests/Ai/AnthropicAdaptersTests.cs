using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Ai.Anthropic;
using NextGenMinds.UnitTests.Quests;

namespace NextGenMinds.UnitTests.Ai;

/// <summary>No network: everything here either fails before a call is made or checks what would be sent.</summary>
public sealed class AnthropicAdaptersTests
{
    private static AnthropicStructuredCaller KeylessCaller() =>
        new(Options.Create(new AnthropicOptions()), TimeProvider.System);

    private static QuestDraftRequest Draft(RejectedDraft? rejected = null) => new(
        ["football"],
        6,
        45,
        "9-12",
        "en",
        QuestPromptValues.Create(QuestFixtures.Data, new QuestRulesOptions()),
        rejected);

    [Fact]
    public async Task GenerateAsync_NoApiKey_FailsAsNotConfiguredWithoutThrowing()
    {
        var generator = new AnthropicQuestGenerator(KeylessCaller(), new PromptLoader());

        var result = await generator.GenerateAsync(Draft(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AiCallOutcomes.NotConfigured, result.Error.Call.Outcome);
        Assert.Equal(AiPurposes.QuestGeneration, result.Error.Call.Purpose);
        Assert.Equal("v3", result.Error.Call.PromptVersion);
        Assert.Equal("claude-haiku-5-5", result.Error.Call.Model);
    }

    [Fact]
    public async Task GenerateAsync_RetryWithRejectedDraft_RendersTheRetryPromptBeforeTheCall()
    {
        var generator = new AnthropicQuestGenerator(KeylessCaller(), new PromptLoader());
        var rejected = new RejectedDraft("{}", ["[pillars.missing] Create is missing."]);

        var result = await generator.GenerateAsync(Draft(rejected), CancellationToken.None);

        // Reaching the "no key" failure means every prompt section rendered with all its placeholders filled.
        Assert.Equal(AiCallOutcomes.NotConfigured, result.Error.Call.Outcome);
    }

    [Fact]
    public async Task ReviewAsync_NoApiKey_FailsAsNotConfigured()
    {
        var reviewer = new AnthropicSafetyReviewer(KeylessCaller(), new PromptLoader());

        var result = await reviewer.ReviewAsync("{}", RuleValues(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AiPurposes.SafetyReview, result.Error.Call.Purpose);
        Assert.Equal(AiCallOutcomes.NotConfigured, result.Error.Call.Outcome);
        // Reaching the "no key" failure means the system and request sections rendered with every placeholder filled.
        Assert.Equal("v2", result.Error.Call.PromptVersion);
    }

    private static IReadOnlyDictionary<string, string> RuleValues() =>
        QuestPromptValues.Create(QuestFixtures.Data, new QuestRulesOptions());

    [Fact]
    public void Create_CommittedSchema_DropsHeaderKeywordsTypesEnumsAndNarrowsLanguage()
    {
        var schema = QuestOutputSchema.Create("en");

        Assert.Null(schema["$schema"]);
        Assert.Null(schema["title"]);
        var language = schema["properties"]!["language"]!.AsObject();
        Assert.Equal("string", language["type"]!.GetValue<string>());
        Assert.Equal(["en"], language["enum"]!.AsArray().Select(node => node!.GetValue<string>()).ToList());
        Assert.Equal(2, schema["properties"]!["schemaVersion"]!["const"]!.GetValue<int>());
        Assert.False(schema["additionalProperties"]!.GetValue<bool>());
    }

    [Fact]
    public void Create_CommittedSchema_RequiresCoachQuestionAndDropsStringConstraints()
    {
        var mission = QuestOutputSchema.Create("en")["properties"]!["missions"]!["items"]!;

        Assert.Contains("coachQuestion", mission["required"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Null(mission["properties"]!["key"]!["maxLength"]);
        Assert.Null(mission["properties"]!["key"]!["pattern"]);
    }

    [Fact]
    public void Create_SchemaWithPropertiesNamedPatternAndMaxLength_KeepsThoseProperties()
    {
        const string schemaJson = """
            {
              "type": "object",
              "properties": {
                "pattern": { "type": "string", "maxLength": 5, "pattern": "^a$" },
                "maxLength": { "type": "integer" },
                "language": { "type": "string" }
              }
            }
            """;

        var properties = QuestOutputSchema.Create(schemaJson, "en")["properties"]!.AsObject();

        Assert.NotNull(properties["pattern"]);
        Assert.NotNull(properties["maxLength"]);
        Assert.Null(properties["pattern"]!["maxLength"]);
        Assert.Null(properties["pattern"]!["pattern"]);
    }

    [Fact]
    public void Create_AnyEnumInTheSchema_HasAType()
    {
        var schema = QuestOutputSchema.Create("en");

        Assert.All(EnumNodes(schema), node => Assert.NotNull(node["type"]));
    }

    [Fact]
    public void Options_Defaults_AreHaikuWithItsPrices()
    {
        using var provider = Build([]);

        var options = provider.GetRequiredService<IOptions<AnthropicOptions>>().Value;

        Assert.Equal("claude-haiku-5-5", options.Model);
        Assert.Equal("medium", options.Effort);
        Assert.Equal(600, options.TimeoutSeconds);
        Assert.Equal(0.10m, options.InputPricePerMillionTokensUsd);
        Assert.Equal(0.50m, options.OutputPricePerMillionTokensUsd);
        Assert.Null(options.ApiKey);
    }

    [Fact]
    public void Options_UnknownEffort_FailsValidation()
    {
        using var provider = Build(new() { ["Ai:Anthropic:Effort"] = "turbo" });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<AnthropicOptions>>().Value);
    }

    [Fact]
    public void Pipeline_NoApiKeyConfigured_StillResolvesFromTheContainer()
    {
        using var provider = Build([]);

        Assert.IsType<QuestGenerationPipeline>(provider.GetRequiredService<IQuestGenerationPipeline>());
    }

    [Fact]
    public async Task GenerateAsync_NoApiKeyConfigured_PipelineFailsWithProviderFailedAndLogsEachAttempt()
    {
        using var provider = Build([]);
        var pipeline = provider.GetRequiredService<IQuestGenerationPipeline>();

        var result = await pipeline.GenerateAsync(new QuestRequest(["football"], 6, 45), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(QuestGenerationErrorCodes.ProviderFailed, result.Error.Code);
        Assert.Equal(QuestGenerationPipeline.MaxAttempts, result.Error.Reasons.Count);
    }

    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAnthropicAi(configuration);
        services.AddQuestsModule(configuration);
        return services.BuildServiceProvider();
    }

    private static IEnumerable<JsonObject> EnumNodes(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                if (obj["enum"] is not null)
                {
                    yield return obj;
                }

                foreach (var (_, child) in obj)
                {
                    foreach (var found in EnumNodes(child))
                    {
                        yield return found;
                    }
                }

                break;
            case JsonArray array:
                foreach (var child in array)
                {
                    foreach (var found in EnumNodes(child))
                    {
                        yield return found;
                    }
                }

                break;
        }
    }
}
