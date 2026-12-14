using System.Text.RegularExpressions;

namespace NextGenMinds.UnitTests.Missions;

/// <summary>Module rule: Missions reads Quest content only through the public IQuestMissions interface, never the quests.* tables.</summary>
public sealed partial class MissionsModuleBoundaryTests
{
    private static string MissionsFolder()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "NextGenMinds.Api")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        return Path.Combine(root.FullName, "src", "NextGenMinds.Api", "Modules", "Missions");
    }

    [GeneratedRegex(@"\.(StoredQuests|QuestRequests)\b|\b(StoredQuest|QuestRequestRecord)\b|""quests""|quests\.""")]
    private static partial Regex QuestTableAccess();

    [Fact]
    public void MissionsCode_NeverTouchesQuestTables()
    {
        var offenders = Directory.EnumerateFiles(MissionsFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(f => QuestTableAccess().IsMatch(File.ReadAllText(f)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void MissionsCode_ReadsQuestContentThroughIQuestMissions()
    {
        var uses = Directory.EnumerateFiles(MissionsFolder(), "*.cs", SearchOption.AllDirectories)
            .Any(f => File.ReadAllText(f).Contains("IQuestMissions", StringComparison.Ordinal));

        Assert.True(uses);
    }
}
