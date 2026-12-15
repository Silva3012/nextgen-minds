using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Progress;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>What the portfolio page and the PDF are both built from: loaded once per request.</summary>
public sealed record PortfolioData(
    string ChildName,
    ProgressView Progress,
    IReadOnlyList<ChildProject> Projects,
    IReadOnlyList<ReadyEvidence> Evidence,
    IReadOnlyDictionary<(Guid AssignmentId, string MissionKey), string> Reflections);
