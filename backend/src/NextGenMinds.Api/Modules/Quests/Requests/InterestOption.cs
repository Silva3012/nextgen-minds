namespace NextGenMinds.Api.Modules.Quests.Requests;

/// <summary>One interest a child can pick: the key the API takes and the word the page shows.</summary>
public sealed record InterestOption(string Key, string Label);
