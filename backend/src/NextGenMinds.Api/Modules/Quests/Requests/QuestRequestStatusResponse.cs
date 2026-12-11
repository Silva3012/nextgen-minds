namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Body of <c>GET /quest-requests/{id}</c>.</summary>
/// <param name="Id">The request id.</param>
/// <param name="Status">Queued, Generating, Ready or Failed.</param>
/// <param name="QuestId">The stored Quest. Only when <paramref name="Status"/> is Ready.</param>
/// <param name="FailureMessage">One friendly sentence for the child. Only when <paramref name="Status"/> is Failed; never the reasons.</param>
public sealed record QuestRequestStatusResponse(
    Guid Id,
    QuestRequestStatus Status,
    Guid? QuestId,
    string? FailureMessage);
