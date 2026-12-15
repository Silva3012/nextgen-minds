using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>One mission in a project section. <c>Photos</c> are decodable JPEG bytes; voice notes are only counted (no audio in the PDF).</summary>
public sealed record PdfMission(Pillar Pillar, string Title, bool Done, string? Reflection, IReadOnlyList<byte[]> Photos, int VoiceNotes);
