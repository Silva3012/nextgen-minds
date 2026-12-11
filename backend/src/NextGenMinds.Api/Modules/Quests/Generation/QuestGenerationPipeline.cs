using Microsoft.Extensions.Options;
using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Ai;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Generation;

/// <summary>
/// Domain rule 4, as code: generate, then schema, rule and request-fidelity checks (retrying with the reasons), then safety review.
/// Adult approval is a later step. Every model call is passed to <see cref="IAiCallLogger"/>, failures included.
/// </summary>
public sealed partial class QuestGenerationPipeline(
    IQuestGenerator generator,
    ISafetyReviewer safetyReviewer,
    IQuestValidator validator,
    RequestFidelityCheck fidelityCheck,
    IAiCallLogger callLogger,
    QuestRuleData ruleData,
    IOptions<QuestRulesOptions> rules,
    ILogger<QuestGenerationPipeline> logger) : IQuestGenerationPipeline
{
    /// <summary>Most generator calls for one request, the first try included.</summary>
    public const int MaxAttempts = 3;

    /// <summary>Quests are English only for now.</summary>
    private const string Language = "en";

    private readonly IReadOnlyDictionary<string, string> _ruleValues = QuestPromptValues.Create(ruleData, rules.Value);

    public async Task<Result<Quest, QuestGenerationFailure>> GenerateAsync(QuestRequest request, CancellationToken cancellationToken)
    {
        var draft = await GenerateValidDraftAsync(request, cancellationToken);
        if (draft.IsFailure)
        {
            return Result<Quest, QuestGenerationFailure>.Failure(draft.Error);
        }

        var review = await safetyReviewer.ReviewAsync(draft.Value.Json, _ruleValues, cancellationToken);
        if (review.IsFailure)
        {
            await callLogger.LogAsync(review.Error.Call, cancellationToken);
            LogFailed(QuestGenerationErrorCodes.ProviderFailed);
            return FailQuest(
                QuestGenerationErrorCodes.ProviderFailed,
                "The safety review could not be completed, so the Quest was not used.",
                [review.Error.Reason]);
        }

        var verdict = review.Value.Value;
        if (!verdict.Safe || verdict.Concerns.Count > 0)
        {
            await callLogger.LogAsync(review.Value.Call with { Outcome = AiCallOutcomes.Unsafe }, cancellationToken);
            LogFailed(QuestGenerationErrorCodes.Unsafe);
            return FailQuest(
                QuestGenerationErrorCodes.Unsafe,
                "The safety review found concerns with the Quest.",
                verdict.Concerns.Count > 0 ? verdict.Concerns : ["The safety review marked the Quest as not safe."]);
        }

        await callLogger.LogAsync(review.Value.Call, cancellationToken);
        LogGenerated();
        return Result<Quest, QuestGenerationFailure>.Success(draft.Value.Quest);
    }

    private async Task<Result<ValidDraft, QuestGenerationFailure>> GenerateValidDraftAsync(
        QuestRequest request,
        CancellationToken cancellationToken)
    {
        RejectedDraft? rejected = null;
        var providerReasons = new List<string>();

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var reply = await generator.GenerateAsync(ToDraftRequest(request, rejected), cancellationToken);
            if (reply.IsFailure)
            {
                // A timeout or provider error uses up the attempt; the next one retries the same request.
                await callLogger.LogAsync(reply.Error.Call, cancellationToken);
                providerReasons.Add($"Attempt {attempt}: {reply.Error.Reason}");
                continue;
            }

            var json = reply.Value.Value;
            var validation = validator.Validate(json);

            // The validator only sees the Quest, so the check against what was asked for runs after it passes.
            var errors = validation.IsSuccess ? fidelityCheck.Check(request, validation.Value) : validation.Error;
            if (errors.Count == 0)
            {
                await callLogger.LogAsync(reply.Value.Call, cancellationToken);
                return Result<ValidDraft, QuestGenerationFailure>.Success(new ValidDraft(json, validation.Value));
            }

            await callLogger.LogAsync(reply.Value.Call with
            {
                Outcome = AiCallOutcomes.Rejected,
                RejectionCodes = errors.Select(error => error.Code).Distinct().ToList(),
            }, cancellationToken);
            rejected = new RejectedDraft(json, errors.Select(Describe).ToList());
        }

        // Nothing valid after MaxAttempts. A rejected draft means the model answered but kept breaking rules.
        if (rejected is null)
        {
            LogFailed(QuestGenerationErrorCodes.ProviderFailed);
            return Fail<ValidDraft>(
                QuestGenerationErrorCodes.ProviderFailed,
                "The AI provider gave no usable answer.",
                providerReasons);
        }

        LogFailed(QuestGenerationErrorCodes.InvalidAfterRetries);
        return Fail<ValidDraft>(
            QuestGenerationErrorCodes.InvalidAfterRetries,
            $"The Quest still broke the rules after {MaxAttempts} attempts.",
            [.. rejected.Problems, .. providerReasons]);
    }

    private QuestDraftRequest ToDraftRequest(QuestRequest request, RejectedDraft? rejected) => new(
        request.Interests,
        request.Sessions,
        request.MinutesPerSession,
        request.AgeBand,
        Language,
        _ruleValues,
        rejected);

    // The same line format the generator's retry prompt shows the model.
    private static string Describe(QuestValidationError error) =>
        error.Path.Length > 0 ? $"[{error.Code}] {error.Path}: {error.Message}" : $"[{error.Code}] {error.Message}";

    private static Result<TValue, QuestGenerationFailure> Fail<TValue>(string code, string message, IReadOnlyList<string> reasons) =>
        Result<TValue, QuestGenerationFailure>.Failure(new QuestGenerationFailure(code, message, reasons));

    private static Result<Quest, QuestGenerationFailure> FailQuest(string code, string message, IReadOnlyList<string> reasons) =>
        Fail<Quest>(code, message, reasons);

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest generated and passed the safety review")]
    private partial void LogGenerated();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Quest generation failed with {Code}")]
    private partial void LogFailed(string code);

    private sealed record ValidDraft(string Json, Quest Quest);
}
