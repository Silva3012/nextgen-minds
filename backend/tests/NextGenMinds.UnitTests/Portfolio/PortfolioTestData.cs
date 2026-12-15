using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Portfolio.Projects;
using NextGenMinds.Api.Modules.Quests.Model;
using QuestPDF.Helpers;

namespace NextGenMinds.UnitTests.Portfolio;

/// <summary>Small builders for the portfolio tests.</summary>
internal static class PortfolioTestData
{
    public static readonly DateTimeOffset T0 = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    public static readonly string[] Keys = ["m1", "m2", "m3", "m4", "show"];

    public static readonly Pillar[] Pillars = [Pillar.Create, Pillar.Discover, Pillar.Engineer, Pillar.Build, Pillar.Show];

    /// <summary>A real JPEG, so the PDF can embed it.</summary>
    public static byte[] Jpeg() => Placeholders.Image(120, 90);

    public static ChildProject Project(
        string title = "Juice lab", int doneCount = 0, bool finished = false, DateTimeOffset? lastActivity = null, Guid? id = null)
    {
        var missions = Keys
            .Select((key, i) => new ProjectMission(key, Pillars[i], $"Mission {i + 1}", i < doneCount ? T0.AddHours(i) : null))
            .ToList();
        return new ChildProject(id ?? Guid.NewGuid(), Guid.NewGuid(), title, finished, T0, lastActivity ?? T0, missions);
    }

    public static ReadyEvidence Evidence(
        Guid assignmentId, string key, EvidenceKind kind = EvidenceKind.Photo, DateTimeOffset? at = null, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), assignmentId, key, kind, $"blob/{Guid.NewGuid():N}", at ?? T0);

    public static ProgressView EmptyProgress() =>
        new([.. SkillLevels.Pillars.Select(p => new PillarProgress(p, PillarLevel.Spark, 0, 2))], []);

    public static PortfolioData Data(
        IReadOnlyList<ChildProject>? projects = null,
        IReadOnlyList<ReadyEvidence>? evidence = null,
        ProgressView? progress = null,
        IReadOnlyDictionary<(Guid, string), string>? reflections = null,
        string name = "Sipho") =>
        new(name, progress ?? EmptyProgress(), projects ?? [], evidence ?? [], reflections ?? new Dictionary<(Guid, string), string>());
}
