using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>A photo or voice note that passed its storage check, as the portfolio reads it.</summary>
public sealed record ReadyEvidence(Guid Id, Guid AssignmentId, string MissionKey, EvidenceKind Kind, string BlobName, DateTimeOffset CreatedAt);
