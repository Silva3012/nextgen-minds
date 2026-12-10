namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>Field messages (plain text) and machine-readable field codes (D-022). Empty errors means valid.</summary>
public sealed record ChildValidation(
    IReadOnlyDictionary<string, string[]> Errors,
    IReadOnlyDictionary<string, string> Codes)
{
    public bool IsValid => Errors.Count == 0;
}
