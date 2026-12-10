using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Families.Children;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Shared.Ai;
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
builder.Services.AddAnthropicAi(builder.Configuration);
builder.Services.AddFamiliesModule();
builder.Services.AddQuestsModule(builder.Configuration);

var app = builder.Build();

await app.MigrateDatabaseIfEnabledAsync();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

// Published in every environment: CI generates the typed frontend client from it (D-008).
app.MapOpenApi();
app.MapHealthEndpoints();
app.MapFamiliesEndpoints();
app.MapChildrenEndpoints();

app.Run();

public partial class Program;
