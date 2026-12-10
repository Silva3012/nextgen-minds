using System.Security.Claims;

namespace NextGenMinds.Api.Shared.Tenancy;

public static class AdultPrincipalExtensions
{
    /// <summary>
    /// The adult's identity inside a principal that may also hold a child identity: the authenticated one that carries
    /// the adult's <see cref="ClaimTypes.NameIdentifier"/>. Null when no adult is signed in.
    /// </summary>
    public static ClaimsIdentity? FindAdultIdentity(this ClaimsPrincipal? principal) =>
        principal?.Identities.FirstOrDefault(
            identity => identity.IsAuthenticated && identity.HasClaim(c => c.Type == ClaimTypes.NameIdentifier));
}
