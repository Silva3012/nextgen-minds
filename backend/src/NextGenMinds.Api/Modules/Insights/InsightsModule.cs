using Microsoft.Extensions.DependencyInjection.Extensions;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.Api.Modules.Insights;

public static class InsightsModule
{
    /// <summary>Registers the database-backed AI call logger. Call it before <c>AddAnthropicAi</c>, which keeps a logger that is already registered.</summary>
    public static IServiceCollection AddInsightsModule(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IAiCallLogger, DbAiCallLogger>();
        services.AddScoped<IAiSpendReader, AiSpendReader>();
        services.AddSingleton<UsageMetrics>();
        services.AddScoped<IUsageEvents, DbUsageEvents>();
        services.AddScoped<IQuestCostReporter, QuestCostReporter>();
        return services;
    }
}
