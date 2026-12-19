using System.Reflection;
using NextGenMinds.Api.Modules.Families.Privacy;
using NextGenMinds.Api.Modules.Insights.Privacy;
using NextGenMinds.Api.Modules.Missions.Privacy;
using NextGenMinds.Api.Modules.Portfolio.Privacy;
using NextGenMinds.Api.Modules.Quests.Privacy;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.UnitTests.Families.Privacy;

/// <summary>D-031: what the export may hold, and the order the erasers run in.</summary>
public sealed class PrivacyContractTests
{
    private static readonly string[] _forbidden =
    [
        "PinHash", "FailedPinAttempts", "PinLockedUntil", "PasswordHash", "SecurityStamp", "ConcurrencyStamp",
        "BlobName", "Url", "Sas", "FamilyId", "RatedQuestId", "RatedByUserId", "LibrarySourceQuestId", "AccessFailedCount", "LockoutEnd",
    ];

    [Fact]
    public void ExportedTypes_NeverHoldASecretALockStateABlobNameOrAnotherFamilysId()
    {
        Type[] exported =
        [
            typeof(ExportChild),
            typeof(ExportedEvidence),
            typeof(ExportedReflection),
            typeof(ExportedConfirmation),
            typeof(ExportedAssignment),
            typeof(ExportedMissionProgress),
            typeof(ExportedQuest),
            typeof(ExportedQuestRequest),
            typeof(ExportedRating),
        ];

        var offenders = exported
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => $"{t.Name}.{p.Name}"))
            .Where(name => _forbidden.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Order_FamiliesRunsLast()
    {
        int[] others = [FamilyDataOrder.Insights, FamilyDataOrder.Portfolio, FamilyDataOrder.Missions, FamilyDataOrder.Quests];

        Assert.All(others, order => Assert.True(order < FamilyDataOrder.Families));
        Assert.Equal(others.Length, others.Distinct().Count());
    }

    [Fact]
    public void Contributors_ImplementOnlyTheRolesTheyPlay()
    {
        Assert.False(typeof(IFamilyDataExporter).IsAssignableFrom(typeof(InsightsDataEraser)));
        Assert.True(typeof(IFamilyDataEraser).IsAssignableFrom(typeof(InsightsDataEraser)));
        Assert.True(typeof(IFamilyFileEraser).IsAssignableFrom(typeof(PortfolioDataContributor)));
        Assert.False(typeof(IFamilyFileEraser).IsAssignableFrom(typeof(QuestsDataContributor)));
        Assert.False(typeof(IFamilyFileEraser).IsAssignableFrom(typeof(MissionsDataContributor)));
        Assert.False(typeof(IFamilyFileEraser).IsAssignableFrom(typeof(FamiliesDataContributor)));
    }
}
