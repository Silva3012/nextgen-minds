namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Body of the 202 answer to <c>POST /quest-requests</c>.</summary>
/// <param name="Id">The request id. Poll <c>GET /quest-requests/{id}</c> with it.</param>
public sealed record QuestRequestCreated(Guid Id);
