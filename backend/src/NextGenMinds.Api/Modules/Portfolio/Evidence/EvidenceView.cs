using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>One confirmed photo or voice note, with a link that reads it for five minutes.</summary>
public sealed record EvidenceView(Guid EvidenceId, EvidenceKind Kind, string ContentType, string Url, DateTimeOffset CreatedAt);
