using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Evals;

/// <summary>
/// Wraps the real reviewer and remembers the last Quest it was given, so the report can show what a "generation.unsafe"
/// verdict was about. Kept in the eval host so the pipeline's public result does not change. The runner is sequential,
/// so there is no locking. The Quest is held in memory for the report only and is never logged.
/// </summary>
internal sealed class CapturingSafetyReviewer(ISafetyReviewer inner, IQuestValidator validator) : ISafetyReviewer
{
    private string? _lastJson;

    public Task<Result<AiOutput<SafetyVerdict>, AiFailure>> ReviewAsync(
        string questJson,
        IReadOnlyDictionary<string, string> ruleValues,
        CancellationToken cancellationToken)
    {
        _lastJson = questJson;
        return inner.ReviewAsync(questJson, ruleValues, cancellationToken);
    }

    /// <summary>Returns the Quest reviewed since the last drain (or null) and forgets it.</summary>
    public BlockedDraft? Drain()
    {
        var json = _lastJson;
        _lastJson = null;
        if (json is null)
        {
            return null;
        }

        var parsed = validator.Validate(json);
        return new BlockedDraft(json, parsed.IsSuccess ? parsed.Value : null);
    }
}
