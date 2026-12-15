namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>A photo of the child's work for a project card, with a link that reads it for five minutes.</summary>
public sealed record ProjectCover(Guid EvidenceId, string Url);
