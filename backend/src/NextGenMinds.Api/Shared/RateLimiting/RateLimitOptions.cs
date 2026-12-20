using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace NextGenMinds.Api.Shared.RateLimiting;

/// <summary>
/// Request limits per client address (D-030). Section <c>RateLimits</c>. Every number is configuration, so staging and
/// tests can raise or lower them; <see cref="Enabled"/> false switches all of it off (Development and the test hosts use
/// generous numbers instead, so the middleware still runs).
/// </summary>
public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    public bool Enabled { get; init; } = true;

    /// <summary>Parent sign-in and sign-up, one shared count per address.</summary>
    [ValidateObjectMembers]
    public WindowLimitOptions SignIn { get; init; } = new() { PermitLimit = 10, WindowSeconds = 60 };

    /// <summary>Child PIN login. The per-child PIN lockout stays on top of this.</summary>
    [ValidateObjectMembers]
    public WindowLimitOptions PinLogin { get; init; } = new() { PermitLimit = 20, WindowSeconds = 60 };

    /// <summary>New Quest requests and regenerations: the ones that can start a paid AI call.</summary>
    [ValidateObjectMembers]
    public WindowLimitOptions QuestRequests { get; init; } = new() { PermitLimit = 10, WindowSeconds = 60 };

    /// <summary>Portfolio PDF downloads, the child's and the parent's together.</summary>
    [ValidateObjectMembers]
    public WindowLimitOptions PdfDownloads { get; init; } = new() { PermitLimit = 5, WindowSeconds = 60 };

    /// <summary>"Download my family's data" (S5.2): a ZIP of every photo, so a few per ten minutes is plenty.</summary>
    [ValidateObjectMembers]
    public WindowLimitOptions FamilyExports { get; init; } = new() { PermitLimit = 3, WindowSeconds = 600 };

    /// <summary>How many PDFs one API instance renders at once. Rendering is CPU- and memory-heavy.</summary>
    [Range(1, 64)]
    public int MaxConcurrentPdfRenders { get; init; } = 2;

    /// <summary>How many more PDF requests wait for a free render slot before the next one is refused with a 429.</summary>
    [Range(0, 100)]
    public int PdfRenderQueueLimit { get; init; } = 3;
}
