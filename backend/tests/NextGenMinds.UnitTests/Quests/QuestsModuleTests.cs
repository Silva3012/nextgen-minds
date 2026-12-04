using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

public sealed class QuestsModuleTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddQuestsModule(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Options_NoConfiguration_UseV1Defaults()
    {
        using var provider = Build([]);

        var options = provider.GetRequiredService<IOptions<QuestRulesOptions>>().Value;

        Assert.Equal(50m, options.MaxTotalCostZar);
        Assert.Equal(25, options.MaxWordsPerStep);
        Assert.Equal(15, options.MaxWordsPerSentence);
    }

    [Fact]
    public void Options_ConfiguredValues_AreUsed()
    {
        using var provider = Build(new() { ["Quests:Rules:MaxTotalCostZar"] = "30" });

        Assert.Equal(30m, provider.GetRequiredService<IOptions<QuestRulesOptions>>().Value.MaxTotalCostZar);
    }

    [Fact]
    public void Options_ZeroWordLimit_FailsValidation()
    {
        using var provider = Build(new() { ["Quests:Rules:MaxWordsPerStep"] = "0" });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<QuestRulesOptions>>().Value);
    }
}
