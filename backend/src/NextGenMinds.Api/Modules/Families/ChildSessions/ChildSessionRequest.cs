namespace NextGenMinds.Api.Modules.Families.ChildSessions;

public sealed record ChildSessionRequest(Guid ChildId, string? Pin);
