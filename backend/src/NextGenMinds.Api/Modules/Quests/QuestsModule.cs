using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.Api.Modules.Quests;

public static class QuestsModule
{
    public static IServiceCollection AddQuestsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<QuestRulesOptions>()
            .Bind(configuration.GetSection(QuestRulesOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(_ => QuestRuleData.LoadEmbedded());
        services.AddSingleton<QuestParser>();

        // One class per rule. A new rule is a new line here.
        services.AddSingleton<IQuestRule, SchemaStructureRule>();
        services.AddSingleton<IQuestRule, PillarCoverageRule>();
        services.AddSingleton<IQuestRule, MaterialsRule>();
        services.AddSingleton<IQuestRule, BlockedActivitiesRule>();
        services.AddSingleton<IQuestRule, FoodAllergyRule>();
        services.AddSingleton<IQuestRule, TimeRule>();
        services.AddSingleton<IQuestRule, ReadingLevelRule>();
        services.AddSingleton<IQuestRule, LanguageRule>();

        services.AddSingleton<IQuestValidator, QuestValidator>();

        services.AddSingleton<RequestFidelityCheck>();

        // Needs IQuestGenerator, ISafetyReviewer and IAiCallLogger from AddAnthropicAi (or fakes in tests).
        services.AddSingleton<IQuestGenerationPipeline, QuestGenerationPipeline>();
        return services;
    }
}
