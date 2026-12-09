using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Generation;

/// <summary>The Quests module's public entry point for making a Quest. M2's background worker calls this.</summary>
public interface IQuestGenerationPipeline
{
    /// <summary>
    /// Generate, validate (retrying with the reasons), then safety-review. Success is a Quest that passed all of it;
    /// failure carries a stable code and the reasons. Provider problems never throw.
    /// </summary>
    Task<Result<Quest, QuestGenerationFailure>> GenerateAsync(QuestRequest request, CancellationToken cancellationToken);
}
