using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Portfolio.Model;

/// <summary>One photo or voice note on one mission of an assignment. The file itself lives in Blob Storage under <see cref="BlobName"/>.</summary>
public sealed class StoredEvidence : ITenantOwned
{
    public Guid Id { get; init; }

    public Guid FamilyId { get; init; }

    public Guid ChildId { get; init; }

    /// <summary>The assignment's id. Only an id: the assignment belongs to the Missions module.</summary>
    public Guid AssignmentId { get; init; }

    /// <summary>The mission's key inside the Quest. Only a key.</summary>
    public string MissionKey { get; init; } = string.Empty;

    public EvidenceKind Kind { get; init; }

    public string ContentType { get; init; } = string.Empty;

    /// <summary>The size the child announced while Pending; the real size in storage once Ready.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Only ids, never names: <c>{familyId}/{assignmentId}/{evidenceId}</c>.</summary>
    public string BlobName { get; init; } = string.Empty;

    public EvidenceStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ConfirmedAt { get; set; }
}
