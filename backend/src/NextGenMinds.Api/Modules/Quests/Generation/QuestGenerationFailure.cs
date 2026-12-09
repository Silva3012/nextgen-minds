namespace NextGenMinds.Api.Modules.Quests.Generation;

/// <summary>Why no Quest came out of the pipeline.</summary>
/// <param name="Code">Stable code, see <see cref="QuestGenerationErrorCodes"/>.</param>
/// <param name="Message">One plain-English sentence.</param>
/// <param name="Reasons">The detail: validator errors, safety concerns or provider problems.</param>
public sealed record QuestGenerationFailure(string Code, string Message, IReadOnlyList<string> Reasons);
