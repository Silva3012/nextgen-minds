namespace NextGenMinds.Api.Shared.Health;

/// <summary>Body of <c>GET /health</c>. Never contains exception details.</summary>
public sealed record HealthResponse(HealthState Status, string Version, HealthState Database);
