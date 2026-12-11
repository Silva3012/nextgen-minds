namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>Where a stored Quest is on its way to a child. Only <see cref="Draft"/> exists until the adult-approval slices.</summary>
public enum QuestStatus
{
    /// <summary>Generated and checked, not yet approved by an adult.</summary>
    Draft,
}
