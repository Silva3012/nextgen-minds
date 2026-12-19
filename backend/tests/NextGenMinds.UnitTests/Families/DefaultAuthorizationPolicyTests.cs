using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Families.Authorization;

namespace NextGenMinds.UnitTests.Families;

public sealed class DefaultAuthorizationPolicyTests
{
    [Fact]
    public async Task DefaultPolicy_BareRequireAuthorization_ExcludesChildSessions()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddFamiliesModule(new ConfigurationBuilder().Build());
        await using var provider = services.BuildServiceProvider();

        var policy = await provider.GetRequiredService<IAuthorizationPolicyProvider>().GetDefaultPolicyAsync();

        Assert.Contains(policy.Requirements, r => r is NoKidModeRequirement);
    }
}
