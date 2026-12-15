using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Progress.Badges;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>Turns loaded data into the portfolio page. Pure: the read link for a cover photo is passed in, so no storage is needed to test it.</summary>
public static class PortfolioViewBuilder
{
    public static PortfolioView Build(PortfolioData data, Func<string, string> readUrl)
    {
        var evidenceByAssignment = data.Evidence.ToLookup(e => e.AssignmentId);
        var stamps = data.Progress.Badges.Select(b => b.Key).ToHashSet(StringComparer.Ordinal);

        var projects = data.Projects
            .OrderByDescending(p => p.LastActivityAt)
            .ThenBy(p => p.AssignmentId)
            .Select(p => ProjectView(p, evidenceByAssignment[p.AssignmentId].ToList(), stamps, readUrl))
            .ToList();
        return new PortfolioView(data.ChildName, data.Progress.Pillars, data.Progress.Badges, projects);
    }

    public static string StampKey(Guid assignmentId) => $"{QuestStampRule.KeyPrefix}{assignmentId:D}";

    private static PortfolioProjectView ProjectView(
        ChildProject project, IReadOnlyList<ReadyEvidence> evidence, HashSet<string> stamps, Func<string, string> readUrl)
    {
        var withEvidence = evidence.Select(e => e.MissionKey).ToHashSet(StringComparer.Ordinal);
        var pillars = project.Missions
            .Where(m => withEvidence.Contains(m.Key))
            .Select(m => m.Pillar)
            .Distinct()
            .Order()
            .ToList();
        var cover = evidence
            .Where(e => e.Kind == EvidenceKind.Photo)
            .OrderByDescending(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .FirstOrDefault();

        return new PortfolioProjectView(
            project.AssignmentId,
            project.QuestTitle,
            project.IsFinished ? ProjectStatus.Finished : ProjectStatus.InProgress,
            project.Missions.Count(m => m.CompletedAt is not null),
            project.Missions.Count,
            pillars,
            stamps.Contains(StampKey(project.AssignmentId)),
            cover is null ? null : new ProjectCover(cover.Id, readUrl(cover.BlobName)),
            project.LastActivityAt);
    }
}
