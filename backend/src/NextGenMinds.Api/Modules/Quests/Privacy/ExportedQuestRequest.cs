using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.Api.Modules.Quests.Privacy;

public sealed record ExportedQuestRequest(
    Guid Id,
    IReadOnlyList<string> Interests,
    string? NoticedText,
    int Sessions,
    int MinutesPerSession,
    QuestRequestStatus Status,
    Guid? QuestId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
