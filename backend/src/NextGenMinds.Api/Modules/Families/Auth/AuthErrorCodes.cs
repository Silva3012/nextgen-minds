namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>Values of the <c>code</c> extension on ProblemDetails responses.</summary>
public static class AuthErrorCodes
{
    public const string EmailTaken = "email_taken";
    public const string InvalidCredentials = "invalid_credentials";
    public const string LockedOut = "locked_out";
}
