using System.Text.RegularExpressions;

namespace NextGenMinds.UnitTests.Portfolio;

/// <summary>Module rules: Portfolio never reads another module's tables, and Missions never references Portfolio (no cycle).</summary>
public sealed partial class PortfolioModuleBoundaryTests
{
    private static string ModulesFolder()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "NextGenMinds.Api")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        return Path.Combine(root.FullName, "src", "NextGenMinds.Api", "Modules");
    }

    private static IEnumerable<string> Files(string module) =>
        Directory.EnumerateFiles(Path.Combine(ModulesFolder(), module), "*.cs", SearchOption.AllDirectories);

    [GeneratedRegex(@"\bdb\.(QuestAssignments|MissionProgress|StoredQuests|QuestRequests|Children|Families)\b|\b(QuestAssignment|MissionProgress|StoredQuest)\b|""(missions|quests|families)""|\b(missions|quests|families)\.""")]
    private static partial Regex OtherModuleTables();

    [Fact]
    public void PortfolioCode_NeverTouchesAnotherModulesTables()
    {
        var offenders = Files("Portfolio").Where(f => OtherModuleTables().IsMatch(File.ReadAllText(f))).Select(Path.GetFileName).ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void MissionsCode_NeverReferencesPortfolio()
    {
        var offenders = Files("Missions")
            .Where(f => File.ReadAllText(f).Contains("Modules.Portfolio", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void PortfolioCode_AsksMissionsThroughItsPublicInterface()
    {
        var uses = Files("Portfolio").Any(f => File.ReadAllText(f).Contains("IMissionLookup", StringComparison.Ordinal));

        Assert.True(uses);
    }
}
