using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Missions.Model;

/// <summary>An approved Quest handed to one child. A Quest has at most one assignment (unique on <see cref="QuestId"/>).</summary>
public sealed class QuestAssignment : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    public Guid ChildId { get; init; }

    /// <summary>The Quest's id. Only an id: the Quest itself belongs to the Quests module.</summary>
    public Guid QuestId { get; init; }

    public AssignmentStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the last mission was finished. Null while the assignment is Active.</summary>
    public DateTimeOffset? CompletedAt { get; set; }
}
