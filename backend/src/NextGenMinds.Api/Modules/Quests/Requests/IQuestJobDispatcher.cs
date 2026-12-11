namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Hands a saved request to the background worker.</summary>
public interface IQuestJobDispatcher
{
    void Enqueue(Guid questRequestId);
}
