using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Quests;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;

namespace NextGenMinds.UnitTests.Quests;

public sealed class JuiceLabTests
{
    [Fact]
    public void Validate_JuiceLabFixture_PassesEveryRule()
    {
        var result = QuestFixtures.Validator().Validate(QuestFixtures.Json("juice-lab.json"));

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Select(e => $"{e.Code} {e.Path}")) : string.Empty);
        Assert.Equal("Juice Lab: The Fresh Stall", result.Value.Title);
        Assert.Equal(QuestLanguage.English, result.Value.Language);
        Assert.Equal(Pillar.Show, result.Value.Missions[^1].Pillar);
    }

    [Fact]
    public void AddQuestsModule_Always_RegistersAllThirteenRules()
    {
        var services = new ServiceCollection();
        services.AddQuestsModule(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        var rules = provider.GetServices<IQuestRule>();

        Assert.Equal(13, rules.Count());
    }

    [Fact]
    public void AddQuestsModule_Always_ResolvesValidatorThatAcceptsJuiceLab()
    {
        var services = new ServiceCollection();
        services.AddQuestsModule(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        var result = provider.GetRequiredService<IQuestValidator>().Validate(QuestFixtures.Json("juice-lab.json"));

        Assert.True(result.IsSuccess);
    }
}
