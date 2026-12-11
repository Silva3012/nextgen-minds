namespace NextGenMinds.Api.Modules.Quests.Approval;

public enum ApprovalFailure
{
    /// <summary>No such Quest in this family.</summary>
    NotFound,

    /// <summary>The Quest exists but is not waiting for a parent's answer (already answered, or never sent).</summary>
    NotAwaitingApproval,
}
