using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Portfolio.Model;

/// <summary>What the child added: a photo of their work or a voice note. Stored as text.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<EvidenceKind>))]
public enum EvidenceKind
{
    Photo,
    Audio,
}
