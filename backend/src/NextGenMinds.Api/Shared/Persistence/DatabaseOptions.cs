namespace NextGenMinds.Api.Shared.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply EF migrations when the API starts. True on staging only (D-019).</summary>
    public bool MigrateOnStartup { get; init; }
}
