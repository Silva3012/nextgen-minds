using Microsoft.AspNetCore.Authorization;

namespace NextGenMinds.Api.Modules.Families.Authorization;

/// <summary>Fails while a child session or this adult's kid-mode marker is present in the request.</summary>
public sealed class NoKidModeRequirement : IAuthorizationRequirement;
