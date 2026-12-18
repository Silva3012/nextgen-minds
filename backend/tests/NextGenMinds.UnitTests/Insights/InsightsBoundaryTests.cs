using System.Reflection;
using NextGenMinds.Api.Modules.Insights;
using NextGenMinds.Api.Modules.Insights.Model;

namespace NextGenMinds.UnitTests.Insights;

/// <summary>D-030 and the module rules: Insights owns the usage events; nobody else reads or writes their table.</summary>
public sealed class InsightsBoundaryTests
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

    [Fact]
    public void OtherModules_NeverTouchTheUsageEventsTableOrTheCostLog()
    {
        var offenders = Directory.EnumerateFiles(ModulesFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Insights{Path.DirectorySeparatorChar}"))
            .Where(f =>
            {
                var text = File.ReadAllText(f);
                return text.Contains("db.UsageEvents", StringComparison.Ordinal)
                    || text.Contains("db.AiCallLogs", StringComparison.Ordinal)
                    || text.Contains("\"UsageEvents\"", StringComparison.Ordinal);
            })
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void UsageEvent_Shape_HoldsOnlyIdsAKindAndATime()
    {
        var names = typeof(UsageEvent).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["ChildId", "FamilyId", "Id", "Kind", "OccurredAt", "SubjectId"], names);
    }

    [Fact]
    public void UsageEventKind_ListsTheSevenKindsOfD030()
    {
        Assert.Equal(
            ["EvidenceAdded", "MissionFinished", "ProjectFinished", "QuestApproved", "QuestGenerated", "QuestRated", "QuestRejected"],
            Enum.GetNames<UsageEventKind>().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void UsageEvent_IsTenantOwned()
    {
        Assert.True(typeof(NextGenMinds.Api.Shared.Tenancy.ITenantOwned).IsAssignableFrom(typeof(UsageEvent)));
    }

    [Fact]
    public void UsageMetrics_MeterName_IsStableForAFutureExporter()
    {
        Assert.Equal("NextGenMinds.Usage", UsageMetrics.MeterName);
    }
}
