using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NextGenMinds.IntegrationTests.Families;

internal static class AuthTestFactory
{
    /// <summary>An API on the given database with the real migrations applied at startup.</summary>
    public static WebApplicationFactory<Program> Create(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Postgres", connectionString);
            builder.UseSetting("Database:MigrateOnStartup", "true");
        });
}
