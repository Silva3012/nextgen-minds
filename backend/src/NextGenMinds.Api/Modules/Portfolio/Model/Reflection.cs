using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Portfolio.Model;

/// <summary>What surprised the child on one mission. At most one per mission (unique on assignment and key).</summary>
public sealed class Reflection : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    public Guid AssignmentId { get; init; }

    public string MissionKey { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; init; }
}
