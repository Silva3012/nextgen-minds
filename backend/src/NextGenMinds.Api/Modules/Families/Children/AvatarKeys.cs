namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>The fixed avatar choices. The frontend draws the child's initial in the matching token colour.</summary>
public static class AvatarKeys
{
    public static IReadOnlyList<string> All { get; } = ["create", "discover", "engineer", "build", "accent", "warning"];
}
