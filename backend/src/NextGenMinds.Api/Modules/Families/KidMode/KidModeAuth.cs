namespace NextGenMinds.Api.Modules.Families.KidMode;

public static class KidModeAuth
{
    /// <summary>Authentication scheme name of the kid-mode marker cookie.</summary>
    public const string Scheme = "KidMode";

    public const string CookieName = "ngm.kidmode";

    /// <summary>
    /// Far longer than the adult cookie (14 days) and never sliding, so the marker cannot lapse while an adult is
    /// signed in. Only a password sign-in or sign-out clears it. 400 days is the longest age browsers keep a cookie.
    /// </summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(400);
}
