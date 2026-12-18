using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Spending limits (D-024). Section <c>QuestLimits</c>. Days and months are UTC.</summary>
public sealed class QuestLimitsOptions
{
    public const string SectionName = "QuestLimits";

    /// <summary>Most Quest requests one child may make in one UTC day, failed ones included.</summary>
    [Range(1, 1_000)]
    public int RequestsPerChildPerDay { get; init; } = 5;

    /// <summary>Most Quest requests all the children of one family may make together in one UTC day (D-030), failed ones included.</summary>
    [Range(1, 10_000)]
    public int RequestsPerFamilyPerDay { get; init; } = 10;

    /// <summary>When this UTC month's AI calls have cost this much in US dollars, new requests are refused until next month.</summary>
    [Range(0.01, 100_000)]
    public decimal MonthlyCostCapUsd { get; init; } = 5m;
}
