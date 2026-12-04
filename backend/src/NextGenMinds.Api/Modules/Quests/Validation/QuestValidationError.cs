namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>One reason a Quest was rejected. Codes are stable: the generator's retry prompt uses them.</summary>
/// <param name="Code">Stable dotted code, see <see cref="QuestErrorCodes"/>.</param>
/// <param name="Message">Plain-English explanation, safe to feed back to the generator.</param>
/// <param name="Path">Where in the Quest JSON, for example <c>missions[2].steps[0]</c>. Empty for the whole Quest.</param>
public sealed record QuestValidationError(string Code, string Message, string Path);
