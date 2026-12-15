using Microsoft.Extensions.DependencyInjection.Extensions;
using NextGenMinds.Api.Modules.Missions.History;
using NextGenMinds.Api.Modules.Missions.Player;
using NextGenMinds.Api.Modules.Quests.Ratings;

namespace NextGenMinds.Api.Modules.Missions;

public static class MissionsModule
{
    public static IServiceCollection AddMissionsModule(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IQuestAssignments, QuestAssignments>();
        services.AddScoped<IMissionLookup, MissionLookup>();
        services.AddScoped<IMissionHistory, MissionHistoryReader>();
        services.AddScoped<IFinishedProjects, FinishedProjects>();
        services.AddScoped<MissionPlayerService>();
        return services;
    }
}
