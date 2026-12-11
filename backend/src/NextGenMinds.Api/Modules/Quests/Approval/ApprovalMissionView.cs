using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Approval;

/// <summary>One mission on a parent's approval card.</summary>
public sealed record ApprovalMissionView(int Order, Pillar Pillar, string Title, int Minutes);
