using System.Threading.Channels;

namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>An in-process queue of request ids (no queue service yet, see the stack table in CLAUDE.md).</summary>
public sealed class QuestJobChannel : IQuestJobDispatcher
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<Guid> Reader => _channel.Reader;

    public void Enqueue(Guid questRequestId) => _channel.Writer.TryWrite(questRequestId);
}
