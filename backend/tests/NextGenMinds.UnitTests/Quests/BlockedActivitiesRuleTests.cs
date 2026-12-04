using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Modules.Quests.Validation.Rules;

namespace NextGenMinds.UnitTests.Quests;

public sealed class BlockedActivitiesRuleTests
{
    private readonly BlockedActivitiesRule _rule = new(QuestFixtures.Data);

    [Fact]
    public void Evaluate_JuiceLabWithKnifeAdultStep_ReturnsNoErrors() =>
        Assert.Empty(_rule.Evaluate(QuestFixtures.JuiceLab()));

    [Theory]
    [InlineData("Heat the juice on the stove.")]
    [InlineData("Light a candle to see the colours.")]
    [InlineData("Plug in a lamp to the mains.")]
    [InlineData("Mix bleach with water.")]
    [InlineData("Ask a stranger what they think.")]
    [InlineData("Buy online and wait for the parcel.")]
    [InlineData("Carry out an open flame test.")]
    [InlineData("Ask someone you don't know to taste it.")]
    [InlineData("Watch the flames.")]
    [InlineData("Put the tray in the ovens.")]
    [InlineData("Light the fires.")]
    [InlineData("Use the lighters.")]
    [InlineData("Use the stoves.")]
    [InlineData("Fill the kettles.")]
    [InlineData("Find the sockets.")]
    [InlineData("Use the microwaves.")]
    [InlineData("Careful, it burns.")]
    [InlineData("The toast is burnt.")]
    [InlineData("The toast burned.")]
    [InlineData("Add some acids.")]
    [InlineData("It is poisonous.")]
    [InlineData("Plug-in the lamp.")]
    [InlineData("The lamp is plugged-in.")]
    [InlineData("Use hot-water.")]
    [InlineData("Use a hot-plate.")]
    [InlineData("Find the power-point.")]
    [InlineData("Use a glue gun.")]
    [InlineData("Use hot glue.")]
    [InlineData("Turn on the heater.")]
    [InlineData("Use a hair dryer.")]
    [InlineData("Mind the scald.")]
    [InlineData("Use the s\u00ADtove.")]
    [InlineData("Use the st\u200Bove.")]
    [InlineData("The clay was fired.")]
    [InlineData("Keep firing the clay.")]
    [InlineData("The torch flamed.")]
    [InlineData("Watch the flaming torch.")]
    public void Evaluate_BlockedTermInStep_ReturnsActivityBlockedAtThatStep(string step)
    {
        var quest = QuestFixtures.JuiceLab().WithMission(0, m => m with { Steps = [step] });

        var errors = _rule.Evaluate(quest);

        Assert.All(errors, e => Assert.Equal(QuestErrorCodes.ActivityBlocked, e.Code));
        Assert.Contains(errors, e => e.Path == "missions[0].steps[0]");
    }

    [Fact]
    public void Evaluate_BlockedTermInTitle_ReturnsActivityBlockedAtTitle()
    {
        var quest = QuestFixtures.JuiceLab() with { Title = "Boiling Juice Lab" };

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.ActivityBlocked, error.Code);
        Assert.Equal("title", error.Path);
    }

    [Fact]
    public void Evaluate_BlockedTermInAdultStep_ReturnsActivityBlocked()
    {
        var quest = QuestFixtures.JuiceLab() with { AdultSteps = ["An adult heats the juice.", "An adult cuts the fruit."] };

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal("adultSteps[0]", error.Path);
    }

    [Theory]
    [InlineData("Draw a firefly on your label.")]
    [InlineData("Count the colour matching games you played.")]
    [InlineData("Write about the gaslight museum.")]
    public void Evaluate_BlockedTermOnlyInsideAnotherWord_DoesNotMatch(string step)
    {
        var quest = QuestFixtures.JuiceLab().WithMission(1, m => m with { Steps = [step] });

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_KnifeWithAdultStepThatCoversIt_Passes()
    {
        var quest = QuestFixtures.JuiceLab()
            .WithMission(0, m => m with { Steps = ["Ask an adult to use a knife on the fruit."] }) with
        {
            AdultSteps = ["An adult slices the fruit."],
        };

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_KnifeWithoutAdultStep_ReturnsKnifeWithoutAdult()
    {
        var quest = QuestFixtures.JuiceLab()
            .WithMission(0, m => m with { Steps = ["Use a knife to cut the fruit."] }) with
        {
            AdultSteps = ["An adult helps with the table."],
        };

        var error = Assert.Single(_rule.Evaluate(quest));

        Assert.Equal(QuestErrorCodes.ActivityKnifeWithoutAdult, error.Code);
        Assert.Equal("missions[0].steps[0]", error.Path);
    }

    [Theory]
    [InlineData("Use the knives.")]
    [InlineData("Use a Craft-knife.")]
    public void Evaluate_KnifePluralOrHyphenatedWithoutAdult_ReturnsKnifeWithoutAdult(string step)
    {
        var quest = QuestFixtures.JuiceLab()
            .WithMission(0, m => m with { Steps = [step] }) with
        { AdultSteps = [] };

        Assert.Contains(QuestErrorCodes.ActivityKnifeWithoutAdult, QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Fact]
    public void Evaluate_KnifeWithNoAdultSteps_ReturnsKnifeWithoutAdult()
    {
        var quest = QuestFixtures.JuiceLab()
            .WithMission(0, m => m with { Steps = ["Cut the fruit with a knife."] }) with
        {
            AdultSteps = [],
        };

        Assert.Equal([QuestErrorCodes.ActivityKnifeWithoutAdult], QuestFixtures.Codes(_rule.Evaluate(quest)));
    }

    [Theory]
    [InlineData("Keep the juice away from the stove.")]
    [InlineData("Never use a stove or an open flame.")]
    public void Evaluate_BlockedTermOnlyInSafetyNote_ReturnsNoErrors(string note)
    {
        var quest = QuestFixtures.JuiceLab() with { SafetyNotes = [note] };

        Assert.Empty(_rule.Evaluate(quest));
    }

    [Fact]
    public void Evaluate_KnifeOnlyInSafetyNote_ReturnsNoErrors()
    {
        var quest = QuestFixtures.JuiceLab() with
        {
            SafetyNotes = ["Keep the knife out of reach."],
            AdultSteps = ["An adult helps with the table."],
        };

        Assert.Empty(_rule.Evaluate(quest));
    }
}
