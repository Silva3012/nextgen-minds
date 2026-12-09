using Microsoft.Extensions.DependencyInjection.Extensions;
using NextGenMinds.Api.Shared.Ai.Anthropic;

namespace NextGenMinds.Api.Shared.Ai;

public static class AiServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Anthropic implementations of <see cref="IQuestGenerator"/> and <see cref="ISafetyReviewer"/>.
    /// Start-up does not need an API key; a call without one fails with the <c>notConfigured</c> outcome.
    /// A host may register its own <see cref="IAiCallLogger"/> first and it is kept.
    /// </summary>
    public static IServiceCollection AddAnthropicAi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AnthropicOptions>()
            .Bind(configuration.GetSection(AnthropicOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IAiCallLogger, LoggerAiCallLogger>();
        services.TryAddSingleton<PromptLoader>(_ => new PromptLoader());
        services.AddSingleton<AnthropicStructuredCaller>();
        services.AddSingleton<IQuestGenerator, AnthropicQuestGenerator>();
        services.AddSingleton<ISafetyReviewer, AnthropicSafetyReviewer>();
        return services;
    }
}
