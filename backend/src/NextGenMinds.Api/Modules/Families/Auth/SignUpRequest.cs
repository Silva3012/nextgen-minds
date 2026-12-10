namespace NextGenMinds.Api.Modules.Families.Auth;

public sealed record SignUpRequest(string Name, string Email, string Password, bool Consent);
