using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Generation.Development;

/// <summary>
/// <c>Ai:Provider = Fake</c>: answers every request with the same known-good Quest, so the app runs end to end with no API key.
/// Development only (see <see cref="QuestsModule.AddQuestAiProvider"/>). It makes no network call and costs nothing.
/// </summary>
public sealed class DevelopmentQuestGenerator : IQuestGenerator
{
    public const string ModelName = "development-fake";

    public Task<Result<AiOutput<string>, AiFailure>> GenerateAsync(QuestDraftRequest request, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(DevelopmentQuestFactory.Create(request), QuestJson.Options);
        var call = new AiCallRecord(AiPurposes.QuestGeneration, "dev", ModelName, 0, 0, 0m, TimeSpan.Zero, AiCallOutcomes.Succeeded);
        return Task.FromResult(Result<AiOutput<string>, AiFailure>.Success(new AiOutput<string>(json, call)));
    }
}
