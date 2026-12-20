using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Modules.Quests.Library.Seed;

/// <summary>Settings for loading the approved library Quests committed in <c>backend/library-seed</c> (S5.3).</summary>
public sealed class LibrarySeedOptions
{
    public const string SectionName = "LibrarySeed";

    /// <summary>Off by default, so tests and local runs never seed. Staging and production switch it on in their environment settings.</summary>
    public bool Enabled { get; init; }

    /// <summary>The folder of seed files. A relative path is read from the API's own folder, where the build copies them.</summary>
    [Required]
    public string Path { get; init; } = "library-seed";
}
