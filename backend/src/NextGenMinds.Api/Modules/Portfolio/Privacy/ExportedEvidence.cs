using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Privacy;

/// <summary>One evidence file as <c>family.json</c> lists it. <c>File</c> is the path inside the ZIP, or null when the file was gone from storage (it is then under <c>missingFiles</c>).</summary>
public sealed record ExportedEvidence(
    Guid Id,
    Guid AssignmentId,
    string MissionKey,
    EvidenceKind Kind,
    string ContentType,
    DateTimeOffset CreatedAt,
    string? File);
