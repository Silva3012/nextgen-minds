namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>Who is signed in. Returned by sign-up, sign-in and <c>GET /auth/me</c>.</summary>
public sealed record AdultSession(Guid AdultId, Guid FamilyId, string DisplayName);
