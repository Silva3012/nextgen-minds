namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>The evidence of one mission: confirmed items (oldest first) and the reflection text, or null when there is none.</summary>
public sealed record MissionEvidenceView(IReadOnlyList<EvidenceView> Items, string? Reflection);
