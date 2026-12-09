namespace NextGenMinds.Api.Shared.Ai;

/// <summary>The safety reviewer's answer.</summary>
/// <param name="Safe">True when the reviewer found nothing to worry about.</param>
/// <param name="Concerns">Plain-English concerns. Empty when safe.</param>
public sealed record SafetyVerdict(bool Safe, IReadOnlyList<string> Concerns);
