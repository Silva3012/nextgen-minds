namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>Body of <c>POST /children</c>. The family always comes from the signed-in adult, never from here.</summary>
public sealed record AddChildRequest(string DisplayName, string Avatar, string AgeBand, string Pin);
