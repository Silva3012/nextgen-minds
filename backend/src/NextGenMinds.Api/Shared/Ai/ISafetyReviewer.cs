using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Shared.Ai;

public interface ISafetyReviewer
{
    /// <summary>
    /// Reads a Quest (already valid JSON) and gives a verdict. Failure means no verdict was obtained,
    /// which the caller must treat as "not safe to use".
    /// </summary>
    /// <param name="questJson">The Quest to review.</param>
    /// <param name="ruleValues">
    /// Values for the prompt's rule placeholders (allowlist, blocked terms), from the Quest validator's own data,
    /// the same ones the generator gets.
    /// </param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<Result<AiOutput<SafetyVerdict>, AiFailure>> ReviewAsync(
        string questJson,
        IReadOnlyDictionary<string, string> ruleValues,
        CancellationToken cancellationToken);
}
