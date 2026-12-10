namespace NextGenMinds.Api.Modules.Families.ChildSessions;

/// <summary>Who is logged in as a child. Returned by <c>POST</c> and <c>GET /auth/child-session</c>.</summary>
public sealed record ChildSession(Guid ChildId, string DisplayName, string Avatar);
