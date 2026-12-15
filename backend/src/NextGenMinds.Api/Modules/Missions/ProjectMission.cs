using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Missions;

/// <summary>One mission of a project, in Quest order. <c>CompletedAt</c> is null while it is not finished. <c>Pillar</c> is Show for the final mission.</summary>
public sealed record ProjectMission(string Key, Pillar Pillar, string Title, DateTimeOffset? CompletedAt);
