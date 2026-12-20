using System.Text.Json.Nodes;
using NextGenMinds.Api.Modules.Quests.Generation.Development;
using NextGenMinds.Api.Modules.Quests.Library.Seed;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.IntegrationTests.Quests;

/// <summary>
/// An API that seeds the Quest library at start from a temporary folder holding one good file, the same Quest again under another
/// name, a Quest that breaks a rule, and a file that is not JSON.
/// </summary>
public sealed class LibrarySeedApiFixture : QuestRequestApiFixture
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "library-seed-" + Guid.NewGuid().ToString("N"));

    private readonly Dictionary<string, string> _settings;

    public LibrarySeedApiFixture()
    {
        Directory.CreateDirectory(_folder);
        var good = LibrarySeedFile.Create(["football", "music"], 6, 45, Quest()).ToJson();
        File.WriteAllText(Path.Combine(_folder, "01-football-music.json"), good);
        // Same Quest content, other file name and a note: one library entry, not two.
        File.WriteAllText(
            Path.Combine(_folder, "02-same-again.json"),
            LibrarySeedFile.Create(["football", "music"], 6, 45, Quest(), new LibrarySeedSource("again", "m", null)).ToJson());
        File.WriteAllText(Path.Combine(_folder, "03-no-discover.json"), WithoutDiscover(good));
        File.WriteAllText(Path.Combine(_folder, "04-not-json.json"), "this is not json");
        _settings = new()
        {
            ["LibrarySeed:Enabled"] = "true",
            ["LibrarySeed:Path"] = _folder,
        };
    }

    protected override IReadOnlyDictionary<string, string> Settings => _settings;

    /// <summary>The Quest in the good file, as the Development generator would make it for these picks.</summary>
    internal static NextGenMinds.Api.Modules.Quests.Model.Quest Quest() =>
        DevelopmentQuestFactory.Create(new QuestDraftRequest(["Football", "Music"], 6, 45, "9-12", "en", new Dictionary<string, string>(), null));

    /// <summary>Waits for the start-up seeding pass to finish (it logs one summary line at the end).</summary>
    internal async Task WaitForSeedAsync()
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (!Logs.Lines.Any(line => line.Contains("Library seed done", StringComparison.Ordinal)))
        {
            Assert.True(DateTimeOffset.UtcNow < deadline, "The library was not seeded within 30 seconds.");
            await Task.Delay(50);
        }
    }

    public override async Task DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(_folder, recursive: true);
    }

    private static string WithoutDiscover(string seedFileJson)
    {
        var node = JsonNode.Parse(seedFileJson)!;
        var missions = node["quest"]!["missions"]!.AsArray();
        for (var i = missions.Count - 1; i >= 0; i--)
        {
            if (missions[i]!["pillar"]!.GetValue<string>() == "Discover")
            {
                missions.RemoveAt(i);
            }
        }

        return node.ToJsonString();
    }
}
