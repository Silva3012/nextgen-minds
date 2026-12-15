using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Families.Children;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Missions.Player;
using NextGenMinds.Api.Modules.Portfolio;
using NextGenMinds.Api.Modules.Portfolio.CheckWork;
using NextGenMinds.Api.Modules.Portfolio.Evidence;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Portfolio.Projects;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Approval;
using NextGenMinds.Api.Modules.Quests.Library;
using NextGenMinds.Api.Modules.Quests.Ratings;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Modules.Quests.Review;
using NextGenMinds.Api.Shared.Health;
using NextGenMinds.Api.Shared.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Postgres")));
builder.Services.AddOptions<DatabaseOptions>()
    .Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddScoped<IDatabaseProbe, DatabaseProbe>();
builder.Services.AddScoped<HealthService>();
// The database logger goes first: AddAnthropicAi keeps a logger that is already registered.
builder.Services.AddInsightsModule();
builder.Services.AddQuestAiProvider(builder.Configuration, builder.Environment);
builder.Services.AddFamiliesModule();
builder.Services.AddMissionsModule();
builder.Services.AddPortfolioModule(builder.Configuration);
builder.Services.AddQuestsModule(builder.Configuration);
builder.Services.AddQuestRequests(builder.Configuration);

var app = builder.Build();

await app.MigrateDatabaseIfEnabledAsync();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

// Published in every environment: CI generates the typed frontend client from it (D-008).
app.MapOpenApi();
app.MapHealthEndpoints();
app.MapFamiliesEndpoints();
app.MapQuestRequestEndpoints();
app.MapQuestEndpoints();
app.MapApprovalEndpoints();
app.MapAssignmentEndpoints();
app.MapEvidenceEndpoints();
app.MapProgressEndpoints();
app.MapPortfolioEndpoints();
app.MapCheckWorkEndpoints();
app.MapQuestLibraryEndpoints();
app.MapRatingEndpoints();

app.Run();

public partial class Program;
