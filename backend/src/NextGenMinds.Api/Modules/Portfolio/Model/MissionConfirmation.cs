using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Portfolio.Model;

/// <summary>
/// A parent looked at a finished mission's evidence and confirmed it. Only confirmed missions raise a pillar level (D-029).
/// At most one per mission (unique on assignment and key). Ids and keys only: no foreign keys to other modules' tables.
/// </summary>
public sealed class MissionConfirmation : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    public Guid ChildId { get; init; }

    public Guid AssignmentId { get; init; }

    public string MissionKey { get; init; } = string.Empty;

    /// <summary>The mission's pillar when it was confirmed (never Show). Kept so levels do not need the Quest to be readable.</summary>
    public Pillar Pillar { get; init; }

    public DateTimeOffset ConfirmedAt { get; init; }

    public Guid ConfirmedByUserId { get; init; }
}
