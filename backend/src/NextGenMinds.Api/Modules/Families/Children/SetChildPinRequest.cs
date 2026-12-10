namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>Body of <c>PUT /children/{id}/pin</c>. The child comes from the route and is looked up in the signed-in family only.</summary>
public sealed record SetChildPinRequest(string Pin);
