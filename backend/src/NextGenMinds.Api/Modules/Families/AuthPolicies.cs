namespace NextGenMinds.Api.Modules.Families;

/// <summary>Names of the authorization policies. <c>AdultOrChild</c> is left for the first slice that needs it.</summary>
public static class AuthPolicies
{
    /// <summary>A signed-in adult with a family and no child session and no kid mode for them in the request (else 403 <c>child_session_active</c> or <c>kid_mode_on</c>).</summary>
    public const string Adult = "Adult";

    /// <summary>A child session together with an adult session of the same family.</summary>
    public const string Child = "Child";

    /// <summary>A signed-in adult with a family, whether or not a child is logged in. Only for switching children.</summary>
    public const string AdultCookie = "AdultCookie";
}
