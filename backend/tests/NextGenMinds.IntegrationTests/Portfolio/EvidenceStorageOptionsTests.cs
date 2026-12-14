using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace NextGenMinds.IntegrationTests.Portfolio;

public sealed class EvidenceStorageOptionsTests
{
    [Fact]
    public void Start_NoBlobConnectionOutsideDevelopment_FailsOnStartWithAClearError()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Postgres", "Host=localhost;Database=none");
            builder.UseSetting("Database:MigrateOnStartup", "false");
            builder.UseSetting("Ai:Anthropic:ApiKey", "not-used");
        });

        var failure = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        var validation = Assert.IsType<OptionsValidationException>(failure is OptionsValidationException ? failure : failure.InnerException ?? failure);
        Assert.Contains("ConnectionString", validation.Message, StringComparison.Ordinal);
    }
}
