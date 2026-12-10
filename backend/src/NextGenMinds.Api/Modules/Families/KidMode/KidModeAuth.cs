namespace NextGenMinds.Api.Modules.Families.KidMode;

public static class KidModeAuth
{
    /// <summary>Authentication scheme name of the kid-mode marker cookie.</summary>
    public const string Scheme = "KidMode";

    public const string CookieName = "ngm.kidmode";

    /// <summary>Same as the adult cookie, so the marker cannot lapse while the adult is still signed in.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);
}
