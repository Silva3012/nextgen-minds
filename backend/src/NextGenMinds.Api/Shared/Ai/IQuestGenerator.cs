using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Shared.Ai;

public interface IQuestGenerator
{
    /// <summary>
    /// Asks the model for one Quest draft. Success carries the raw JSON text (untrusted: the caller validates it).
    /// Failure carries the reason; it never throws for a provider problem.
    /// </summary>
    Task<Result<AiOutput<string>, AiFailure>> GenerateAsync(QuestDraftRequest request, CancellationToken cancellationToken);
}
