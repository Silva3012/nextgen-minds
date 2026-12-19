namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>Body of <c>POST /families/me/delete</c>: the adult's password and the word <c>DELETE</c>.</summary>
public sealed record DeleteFamilyRequest(string? Password, string? Confirmation);
