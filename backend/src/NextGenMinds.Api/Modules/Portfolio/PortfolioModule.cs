using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.CheckWork;
using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Modules.Portfolio.Pdf;
using NextGenMinds.Api.Modules.Portfolio.Privacy;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Portfolio.Progress.Badges;
using NextGenMinds.Api.Modules.Portfolio.Projects;
using NextGenMinds.Api.Modules.Portfolio.Storage;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Portfolio;

public static class PortfolioModule
{
    public static IServiceCollection AddPortfolioModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EvidenceStorageOptions>()
            .Bind(configuration.GetSection(EvidenceStorageOptions.SectionName))
            .Configure(options => options.ConnectionString = configuration.GetConnectionString(EvidenceStorageOptions.ConnectionStringName) ?? string.Empty)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IEvidenceStorage, AzureEvidenceStorage>();
        services.AddSingleton<ReflectionScreen>();
        services.AddSingleton<EvidenceValidator>();
        services.AddScoped<EvidenceService>();

        services.AddOptions<UploadCleanupOptions>()
            .Bind(configuration.GetSection(UploadCleanupOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<PendingUploadCleanup>();
        services.AddHostedService<PendingUploadSweeper>();
        services.AddScoped<ReflectionService>();
        // Missions owns this abstraction (the Finish rule); Portfolio answers it.
        services.AddScoped<IMissionEvidence, EvidenceFinishCheck>();

        services.AddScoped<IBadgeRule, FirstMissionRule>();
        services.AddScoped<IBadgeRule, QuestStampRule>();
        services.AddScoped<IBadgeRule, PillarPractiseRule>();
        services.AddScoped<ProgressBuilder>();
        services.AddScoped<ProgressService>();
        services.AddScoped<CheckWorkService>();

        PdfSettings.Apply();
        services.AddScoped<PortfolioDataContributor>();
        services.AddScoped<IFamilyDataExporter>(sp => sp.GetRequiredService<PortfolioDataContributor>());
        services.AddScoped<IFamilyDataEraser>(sp => sp.GetRequiredService<PortfolioDataContributor>());
        services.AddScoped<IFamilyFileEraser>(sp => sp.GetRequiredService<PortfolioDataContributor>());

        services.AddScoped<PortfolioLoader>();
        services.AddScoped<PortfolioService>();
        services.AddScoped<PortfolioPdfService>();
        services.AddSingleton<PdfRenderGate>();
        return services;
    }
}
