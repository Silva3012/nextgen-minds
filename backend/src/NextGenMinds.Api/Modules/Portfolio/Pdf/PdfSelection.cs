using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Projects;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>What goes into the PDF after the limits: the projects (newest first) and the photos to download.</summary>
public sealed record PdfSelection(
    IReadOnlyList<ChildProject> Projects,
    IReadOnlyList<ReadyEvidence> Photos,
    bool OlderProjectsTrimmed,
    bool PhotosTrimmed);
