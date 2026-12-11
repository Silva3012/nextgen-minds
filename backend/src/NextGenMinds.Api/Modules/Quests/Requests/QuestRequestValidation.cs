namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Field messages (plain text) and machine-readable field codes (D-022). Empty errors means valid.</summary>
public sealed record QuestRequestValidation(
    IReadOnlyDictionary<string, string[]> Errors,
    IReadOnlyDictionary<string, string> Codes)
{
    public bool IsValid => Errors.Count == 0;
}
