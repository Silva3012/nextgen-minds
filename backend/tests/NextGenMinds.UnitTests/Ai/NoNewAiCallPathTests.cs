namespace NextGenMinds.UnitTests.Ai;

/// <summary>S3.3 (D-027): coach questions are written with the Quest. Only quest generation and safety review may call the provider.</summary>
public sealed class NoNewAiCallPathTests
{
    private static string ApiFolder()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "NextGenMinds.Api")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        return Path.Combine(root.FullName, "src", "NextGenMinds.Api");
    }

    [Fact]
    public void ProviderCaller_IsUsedOnlyByTheGeneratorAndTheSafetyReviewer()
    {
        var users = Directory.EnumerateFiles(ApiFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("AnthropicStructuredCaller", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(
            ["AiServiceCollectionExtensions.cs", "AnthropicQuestGenerator.cs", "AnthropicSafetyReviewer.cs", "AnthropicStructuredCaller.cs"],
            users);
    }

    [Fact]
    public void ModulesOutsideQuests_NeverUseAnAiProviderInterface()
    {
        var modules = Path.Combine(ApiFolder(), "Modules");
        var offenders = Directory.EnumerateFiles(modules, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Quests{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f) is var t && (t.Contains("IQuestGenerator", StringComparison.Ordinal)
                || t.Contains("ISafetyReviewer", StringComparison.Ordinal) || t.Contains("ICoach", StringComparison.Ordinal)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void NoCoachAiInterfaceOrImplementationExists()
    {
        var found = Directory.EnumerateFiles(ApiFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f).Contains("interface ICoach", StringComparison.Ordinal)
                || File.ReadAllText(f).Contains(": ICoach", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(found);
    }
}
