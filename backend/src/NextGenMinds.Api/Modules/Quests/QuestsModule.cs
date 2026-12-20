using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Approval;
using NextGenMinds.Api.Modules.Quests.Generation;
using NextGenMinds.Api.Modules.Quests.Generation.Development;
using NextGenMinds.Api.Modules.Quests.Library;
using NextGenMinds.Api.Modules.Quests.Library.Seed;
using NextGenMinds.Api.Modules.Quests.Privacy;
using NextGenMinds.Api.Modules.Quests.Ratings;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Review;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Privacy;
using NextGenMinds.Api.Shared.Safety;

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
        services.AddSingleton<IQuestRule, MissionKeyRule>();
        services.AddSingleton<IQuestRule, CoachQuestionShapeRule>();
        services.AddSingleton<IQuestRule, CoachQuestionLengthRule>();
        services.AddSingleton<IQuestRule, CoachQuestionOpenRule>();
        services.AddSingleton<IQuestRule, CoachQuestionPersonalDetailsRule>();

        services.AddSingleton<IQuestValidator, QuestValidator>();

        services.AddSingleton<RequestFidelityCheck>();

        // Needs IQuestGenerator, ISafetyReviewer and IAiCallLogger from AddAnthropicAi (or fakes in tests).
        services.AddSingleton<IQuestGenerationPipeline, QuestGenerationPipeline>();
        return services;
    }

    /// <summary>
    /// What the API adds on top of <see cref="AddQuestsModule"/>: child requests, limits and the background worker.
    /// They need the database, so the evals runner and the tools do not register them.
    /// </summary>
    public static IServiceCollection AddQuestRequests(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<QuestLimitsOptions>()
            .Bind(configuration.GetSection(QuestLimitsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(sp => new BlockedTermScreen(sp.GetRequiredService<QuestRuleData>().BlockedTerms));
        services.AddSingleton<QuestRequestValidator>();
        services.AddSingleton<QuestJobChannel>();
        services.AddSingleton<IQuestJobDispatcher>(sp => sp.GetRequiredService<QuestJobChannel>());
        services.AddScoped<QuestRequestService>();
        services.AddScoped<QuestReviewService>();
        services.AddScoped<IQuestMissions, QuestMissions>();
        services.AddScoped<ApprovalService>();
        services.AddSingleton<RatingValidator>();
        services.AddScoped<QuestRatingService>();
        services.AddScoped<QuestLibrary>();
        services.AddScoped<DailyRequestLimit>();
        services.AddScoped<QuestLibraryService>();
        services.AddOptions<LibrarySeedOptions>()
            .Bind(configuration.GetSection(LibrarySeedOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<LibrarySeedChecker>();
        services.AddScoped<QuestLibrarySeeder>();
        services.AddHostedService<LibrarySeedWorker>();
        services.AddScoped<QuestRequestProcessor>();
        services.AddScoped<QuestsDataContributor>();
        services.AddScoped<IFamilyDataExporter>(sp => sp.GetRequiredService<QuestsDataContributor>());
        services.AddScoped<IFamilyDataEraser>(sp => sp.GetRequiredService<QuestsDataContributor>());
        services.AddHostedService<QuestGenerationWorker>();
        return services;
    }

    /// <summary>
    /// Registers the generator and safety reviewer named by <c>Ai:Provider</c>: <c>Anthropic</c> (the default) or <c>Fake</c>.
    /// Fake returns one known-good Quest with no network call, so it is allowed in Development only: any other environment
    /// (staging, production) with <c>Fake</c> fails at start-up, so a real child can never get a pretend Quest.
    /// </summary>
    public static IServiceCollection AddQuestAiProvider(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var provider = configuration[AiProviderNames.ConfigKey] ?? AiProviderNames.Anthropic;
        switch (provider)
        {
            case AiProviderNames.Anthropic:
                return services.AddAnthropicAi(configuration);
            case AiProviderNames.Fake when environment.IsDevelopment():
                services.AddSingleton<IQuestGenerator, DevelopmentQuestGenerator>();
                services.AddSingleton<ISafetyReviewer, DevelopmentSafetyReviewer>();
                return services;
            case AiProviderNames.Fake:
                throw new InvalidOperationException(
                    $"{AiProviderNames.ConfigKey}={AiProviderNames.Fake} is only allowed in the Development environment.");
            default:
                throw new InvalidOperationException(
                    $"{AiProviderNames.ConfigKey} must be {AiProviderNames.Anthropic} or {AiProviderNames.Fake}, not '{provider}'.");
        }
    }
}
