namespace NextGenMinds.Api.Modules.Families.ChildSessions;

public static class ChildSessionAuth
{
    /// <summary>Authentication scheme name of the child cookie.</summary>
    public const string Scheme = "ChildSession";

    public const string CookieName = "ngm.child";

    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(60);
}
