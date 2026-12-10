using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NextGenMinds.IntegrationTests;

internal static class HealthTestFactory
{
    public static WebApplicationFactory<Program> Create(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Postgres", connectionString);
            // The factory runs as Development, where migrate-on-start is on (D-021). Health tests use
            // unreachable or empty databases on purpose, so they must start without migrating.
            builder.UseSetting("Database:MigrateOnStartup", "false");
        });
}
