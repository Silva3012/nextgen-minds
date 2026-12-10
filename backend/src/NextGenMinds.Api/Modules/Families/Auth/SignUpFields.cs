namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>Field names used in validation errors (match the JSON property names of <see cref="SignUpRequest"/>).</summary>
public static class SignUpFields
{
    public const string Name = "name";
    public const string Email = "email";
    public const string Password = "password";
    public const string Consent = "consent";
}
