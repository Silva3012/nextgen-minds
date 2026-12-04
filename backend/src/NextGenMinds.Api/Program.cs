using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Health;
using NextGenMinds.Api.Shared.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Postgres")));
builder.Services.AddScoped<IDatabaseProbe, DatabaseProbe>();
builder.Services.AddScoped<IHealthService, HealthService>();

var app = builder.Build();

app.UseExceptionHandler();

// Published in every environment: CI generates the typed frontend client from it (D-008).
app.MapOpenApi();
app.MapHealthEndpoints();

app.Run();

public partial class Program;
