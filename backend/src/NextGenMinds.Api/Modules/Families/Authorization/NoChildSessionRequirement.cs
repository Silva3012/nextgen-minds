using Microsoft.AspNetCore.Authorization;

namespace NextGenMinds.Api.Modules.Families.Authorization;

/// <summary>Fails while the request carries a valid child session cookie.</summary>
public sealed class NoChildSessionRequirement : IAuthorizationRequirement;
