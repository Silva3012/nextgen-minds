using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>Outcome of checking an upload request or a reflection. Empty <see cref="Errors"/> means valid and the parsed values are set.</summary>
public sealed record EvidenceValidation(
    IReadOnlyDictionary<string, string[]> Errors,
    IReadOnlyDictionary<string, string> Codes,
    EvidenceKind Kind = default,
    string ContentType = "",
    string Text = "")
{
    public bool IsValid => Errors.Count == 0;
}
