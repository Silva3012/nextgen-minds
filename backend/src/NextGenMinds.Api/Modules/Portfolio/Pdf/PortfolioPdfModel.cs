using NextGenMinds.Api.Modules.Portfolio.Progress;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>
/// Everything the portfolio PDF shows, as plain data, so the layout can be tested without a database or storage.
/// <c>ChildName</c> is the display (first) name only.
/// </summary>
/// <param name="MadeOn">The day the PDF was made.</param>
/// <param name="Pillars">The four pillar levels.</param>
/// <param name="Badges">Badges, newest first.</param>
/// <param name="Projects">At most <see cref="PortfolioPdfLimits.MaxProjects"/>, newest first.</param>
/// <param name="OlderProjectsTrimmed">True when older projects were left out to stay within the limit.</param>
/// <param name="PhotosTrimmed">True when some photos were left out to stay within the limit.</param>
public sealed record PortfolioPdfModel(
    string ChildName,
    DateOnly MadeOn,
    IReadOnlyList<PillarProgress> Pillars,
    IReadOnlyList<BadgeView> Badges,
    IReadOnlyList<PdfProject> Projects,
    bool OlderProjectsTrimmed,
    bool PhotosTrimmed);
