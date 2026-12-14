using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Missions.Model;

/// <summary>A child finished one mission of an assignment. A mission is finished at most once (unique on assignment and key).</summary>
public sealed class MissionProgress : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    public Guid AssignmentId { get; init; }

    /// <summary>The mission's key inside the Quest. Only a key: the mission itself belongs to the Quests module.</summary>
    public string MissionKey { get; init; } = string.Empty;

    public DateTimeOffset CompletedAt { get; init; }
}
