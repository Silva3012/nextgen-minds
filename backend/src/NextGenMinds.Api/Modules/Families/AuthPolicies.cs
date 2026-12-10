namespace NextGenMinds.Api.Modules.Families;

/// <summary>Names of the authorization policies. S1.3 adds the child and adult-or-child ones.</summary>
public static class AuthPolicies
{
    /// <summary>A signed-in adult (adult cookie) who belongs to a family.</summary>
    public const string Adult = "Adult";
}
