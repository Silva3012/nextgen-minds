using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Shared.Ai;

public interface ISafetyReviewer
{
    /// <summary>
    /// Reads a Quest (already valid JSON) and gives a verdict. Failure means no verdict was obtained,
    /// which the caller must treat as "not safe to use".
    /// </summary>
    Task<Result<AiOutput<SafetyVerdict>, AiFailure>> ReviewAsync(string questJson, CancellationToken cancellationToken);
}
