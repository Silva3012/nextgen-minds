using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.RateLimiting;

/// <summary>
/// An API with low request limits (three a minute, two PDFs a minute, one render at a time and no queue) that trusts
/// <c>X-Forwarded-For</c> so each test can have its own client address and the spoofing rule can be tested.
/// </summary>
public sealed class RateLimitApiFixture : QuestRequestApiFixture
{
    private static readonly Dictionary<string, string> _settings = new()
    {
        ["RateLimits:Enabled"] = "true",
        ["RateLimits:SignIn:PermitLimit"] = "3",
        ["RateLimits:PinLogin:PermitLimit"] = "3",
        ["RateLimits:QuestRequests:PermitLimit"] = "3",
        ["RateLimits:PdfDownloads:PermitLimit"] = "2",
        ["RateLimits:FamilyExports:PermitLimit"] = "2",
        ["RateLimits:MaxConcurrentPdfRenders"] = "1",
        ["RateLimits:PdfRenderQueueLimit"] = "0",
        ["Proxy:TrustForwardedFor"] = "true",
    };

    protected override IReadOnlyDictionary<string, string> Settings => _settings;
}
