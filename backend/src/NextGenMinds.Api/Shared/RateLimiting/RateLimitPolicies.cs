namespace NextGenMinds.Api.Shared.RateLimiting;

/// <summary>Names of the rate-limit policies, for <c>RequireRateLimiting</c>.</summary>
public static class RateLimitPolicies
{
    public const string SignIn = "sign-in";
    public const string PinLogin = "pin-login";
    public const string QuestRequests = "quest-requests";
    public const string PdfDownloads = "pdf-downloads";
    public const string FamilyExports = "family-exports";
}
