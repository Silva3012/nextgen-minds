using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.UnitTests.Shared;

/// <summary>D-030: a bad rate-limit number stops the app at start instead of silently blocking everyone.</summary>
public sealed class RateLimitOptionsTests
{
    private static ServiceProvider Build(string key, string value)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [key] = value }).Build();
        return new ServiceCollection().AddLogging().AddApiRateLimiting(configuration).BuildServiceProvider();
    }

    [Fact]
    public void Validate_SignInPermitLimitZero_ThrowsOptionsValidationException()
    {
        using var provider = Build("RateLimits:SignIn:PermitLimit", "0");

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<RateLimitOptions>>().Value);
    }

    [Fact]
    public void Validate_DefaultNumbers_AreAccepted()
    {
        using var provider = Build("RateLimits:Enabled", "true");

        Assert.Equal(10, provider.GetRequiredService<IOptions<RateLimitOptions>>().Value.SignIn.PermitLimit);
    }
}
