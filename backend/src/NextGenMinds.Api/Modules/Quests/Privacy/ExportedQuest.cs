using System.Text.Json;
using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.Api.Modules.Quests.Privacy;

/// <summary>A Quest as <c>family.json</c> lists it. <c>Content</c> is the Quest itself as JSON. The library original a copy came from is not named: it is another family's.</summary>
public sealed record ExportedQuest(
    Guid Id,
    Guid QuestRequestId,
    QuestStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? ApprovedAt,
    bool IsLibraryCopy,
    JsonElement? Content);
