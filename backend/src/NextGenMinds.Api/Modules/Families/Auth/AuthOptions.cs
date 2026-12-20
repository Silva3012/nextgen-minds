using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>Settings for the adult sign-in. Section <c>Auth</c>.</summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>
    /// How often the adult cookie is checked against the database (the security stamp). After sign-out or after the family is
    /// deleted, a copy of the cookie stops working within this time (D-032).
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "01:00:00")]
    public TimeSpan SecurityStampValidationInterval { get; init; } = TimeSpan.FromMinutes(1);
}
