namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>One project section of the PDF.</summary>
public sealed record PdfProject(string Title, bool Finished, int MissionsDone, int MissionsTotal, bool HasStamp, IReadOnlyList<PdfMission> Missions);
