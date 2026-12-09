namespace NextGenMinds.Api.Modules.Families.Auth;

public enum AuthFailure
{
    /// <summary>Wrong password or unknown email. Deliberately one case so the answer gives no hint.</summary>
    InvalidCredentials,
    LockedOut,
    NotSignedIn,
}
