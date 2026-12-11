using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.GenerateQuest;

/// <summary>Keeps every logged call so the tool can print them as a table at the end.</summary>
internal sealed class CollectingAiCallLogger : IAiCallLogger
{
    private readonly List<AiCallRecord> _calls = [];

    public IReadOnlyList<AiCallRecord> Calls => _calls;

    public Task LogAsync(AiCallRecord call, CancellationToken cancellationToken)
    {
        _calls.Add(call);
        return Task.CompletedTask;
    }
}
