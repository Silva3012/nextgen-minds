using NextGenMinds.Api.Modules.Quests.Validation;

namespace D010.ProviderSpike;

internal sealed record AttemptLog(int Attempt, ProviderReply Reply, IReadOnlyList<QuestValidationError> Errors, decimal CostUsd)
{
    public bool Passed => Reply.Error is null && Errors.Count == 0;
}

internal sealed record QuestRun(ProviderConfig Provider, SpikeRequest Request, IReadOnlyList<AttemptLog> Attempts)
{
    public bool Passed => Attempts.Count > 0 && Attempts[^1].Passed;

    public bool PassedFirstTry => Attempts.Count > 0 && Attempts[0].Passed;

    public string? FinalText => Attempts.Count > 0 ? Attempts[^1].Reply.Text : null;

    public decimal CostUsd => Attempts.Sum(a => a.CostUsd);
}

/// <summary>generate → validate → retry with the reasons (max 3 attempts), as D-005 describes. No safety review in the spike.</summary>
internal sealed class SpikeRunner(IQuestValidator validator, string systemPrompt)
{
    public const int MaxAttempts = 3;

    public async Task<QuestRun> RunAsync(ProviderConfig config, IChatProvider provider, SpikeRequest request, CancellationToken cancellationToken)
    {
        var turns = new List<ChatTurn> { new("user", QuestPrompt.Request(request)) };
        var attempts = new List<AttemptLog>();
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var reply = await provider.CompleteAsync(systemPrompt, turns, cancellationToken);
            var cost = (reply.InputTokens * config.InputUsdPerM + reply.OutputTokens * config.OutputUsdPerM) / 1_000_000m;
            IReadOnlyList<QuestValidationError> errors = [];
            if (reply.Text is not null)
            {
                var result = validator.Validate(reply.Text);
                errors = result.IsSuccess ? [] : result.Error;
            }

            var log = new AttemptLog(attempt, reply, errors, cost);
            attempts.Add(log);
            if (log.Passed || reply.Text is null)
            {
                break; // passed, or a transport/refusal failure that a retry prompt cannot fix
            }

            turns.Add(new ChatTurn("assistant", reply.Text));
            turns.Add(new ChatTurn("user", QuestPrompt.Retry(errors)));
        }

        return new QuestRun(config, request, attempts);
    }
}
