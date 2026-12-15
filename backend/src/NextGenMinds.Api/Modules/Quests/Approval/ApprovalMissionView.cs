using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Quests.Approval;

/// <summary>One mission on a parent's approval card. <c>CoachQuestion</c> is the one the child will see (the fixed pillar question for a v1 Quest).</summary>
public sealed record ApprovalMissionView(int Order, Pillar Pillar, string Title, int Minutes, string CoachQuestion);
