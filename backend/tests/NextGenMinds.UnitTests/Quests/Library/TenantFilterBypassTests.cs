namespace NextGenMinds.UnitTests.Quests.Library;

/// <summary>D-025: the cross-family read lives in QuestLibrary only. Any other bypass of the tenant filter is a deliberate, listed exception.</summary>
public sealed class TenantFilterBypassTests
{
    // Background work runs with no signed-in user: generation looks a request up by id, and the upload sweeper reads every
    // family's stale Pending evidence.
    private static readonly string[] _allowed =
    [
        "Modules/Portfolio/Evidence/PendingUploadCleanup.cs",
        "Modules/Quests/Library/QuestLibrary.cs",
        "Modules/Quests/Requests/QuestGenerationWorker.cs",
        "Modules/Quests/Requests/QuestRequestProcessor.cs",
    ];

    [Fact]
    public void IgnoreQueryFilters_InProductionCode_AppearsOnlyInTheAllowedFiles()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "NextGenMinds.Api")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var api = Path.Combine(root.FullName, "src", "NextGenMinds.Api");
        var found = Directory.EnumerateFiles(api, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                && !f.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}"))
            .Where(f => File.ReadAllText(f).Contains("IgnoreQueryFilters", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(api, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(_allowed.Order(StringComparer.Ordinal), found);
    }
}
