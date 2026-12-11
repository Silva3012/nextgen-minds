using Microsoft.Extensions.DependencyInjection.Extensions;

namespace NextGenMinds.Api.Modules.Missions;

public static class MissionsModule
{
    public static IServiceCollection AddMissionsModule(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IQuestAssignments, QuestAssignments>();
        return services;
    }
}
