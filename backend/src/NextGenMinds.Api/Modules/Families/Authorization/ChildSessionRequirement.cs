using Microsoft.AspNetCore.Authorization;

namespace NextGenMinds.Api.Modules.Families.Authorization;

/// <summary>Needs a child identity and an adult identity in the principal, both with the same family.</summary>
public sealed class ChildSessionRequirement : IAuthorizationRequirement;
