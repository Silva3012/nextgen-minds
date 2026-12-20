using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Storage;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Portfolio.Privacy;

/// <summary>
/// The Portfolio module's part of export and delete (D-031): evidence rows and files, reflections and mission confirmations.
/// Files are named after the child, the project and the mission, never after a blob name; the blob name is not in the export.
/// </summary>
public sealed class PortfolioDataContributor(
    AppDbContext db,
    IEvidenceStorage storage,
    IFamilyChildren children,
    IMissionHistory history) : IFamilyDataExporter, IFamilyDataEraser, IFamilyFileEraser
{
    public int Order => FamilyDataOrder.Portfolio;

    public async Task ExportAsync(Guid familyId, IFamilyExportWriter writer, CancellationToken cancellationToken)
    {
        // Which child and project each assignment belongs to, and the titles to name files with. Asked of Missions through its public interface.
        var names = await children.ListNamesAsync(cancellationToken);
        var projects = new Dictionary<Guid, (Guid ChildId, string Title, Dictionary<string, string> MissionTitles)>();
        foreach (var childId in names.Keys.Order())
        {
            foreach (var project in await history.GetProjectsForChildAsync(childId, cancellationToken))
            {
                projects[project.AssignmentId] = (childId, project.QuestTitle, project.Missions.ToDictionary(m => m.Key, m => m.Title));
            }
        }

        await ExportEvidenceAsync(familyId, writer, names, projects, cancellationToken);
        await ExportReflectionsAsync(familyId, writer, projects, cancellationToken);
        await ExportConfirmationsAsync(familyId, writer, cancellationToken);
    }

    public async Task<int> DeleteFilesAsync(Guid familyId, CancellationToken cancellationToken) =>
        // Every blob name starts with the family id (EvidenceRules.BlobNameFor), including uploads that were never confirmed.
        await storage.DeleteByPrefixAsync($"{familyId:D}/", cancellationToken);

    public async Task<int> DeleteRowsAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var evidence = await db.Evidence.IgnoreQueryFilters().Where(e => e.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
        var reflections = await db.Reflections.IgnoreQueryFilters().Where(r => r.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
        var confirmations = await db.MissionConfirmations.IgnoreQueryFilters().Where(c => c.FamilyId == familyId).ExecuteDeleteAsync(cancellationToken);
        return evidence + reflections + confirmations;
    }

    private async Task ExportEvidenceAsync(
        Guid familyId,
        IFamilyExportWriter writer,
        IReadOnlyDictionary<Guid, string> names,
        Dictionary<Guid, (Guid ChildId, string Title, Dictionary<string, string> MissionTitles)> projects,
        CancellationToken cancellationToken)
    {
        // Ready files only: a Pending row is an upload link that was handed out and never confirmed, not something the family kept.
        var rows = await db.Evidence
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(e => e.FamilyId == familyId && e.Status == EvidenceStatus.Ready)
            .OrderBy(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        var paths = new EvidenceExportPaths();
        var byChild = new Dictionary<Guid, List<ExportedEvidence>>();
        foreach (var row in rows)
        {
            projects.TryGetValue(row.AssignmentId, out var project);
            var missionTitle = project.MissionTitles is not null && project.MissionTitles.TryGetValue(row.MissionKey, out var title)
                ? title
                : row.MissionKey;
            var path = paths.Next(
                row.ChildId,
                names.GetValueOrDefault(row.ChildId, "child"),
                row.AssignmentId,
                project.Title ?? "project",
                row.MissionKey,
                missionTitle,
                row.ContentType);

            string? file = null;
            var content = await storage.OpenReadAsync(row.BlobName, cancellationToken);
            if (content is null)
            {
                writer.ReportMissingFile(path);
            }
            else
            {
                await using (content)
                {
                    await writer.AddFileAsync(path, content, cancellationToken);
                }

                file = path;
            }

            if (!byChild.TryGetValue(row.ChildId, out var list))
            {
                list = [];
                byChild[row.ChildId] = list;
            }

            list.Add(new ExportedEvidence(row.Id, row.AssignmentId, row.MissionKey, row.Kind, row.ContentType, row.CreatedAt, file));
        }

        foreach (var (childId, list) in byChild)
        {
            writer.AddChildSection(childId, "evidence", list);
        }
    }

    private async Task ExportReflectionsAsync(
        Guid familyId,
        IFamilyExportWriter writer,
        Dictionary<Guid, (Guid ChildId, string Title, Dictionary<string, string> MissionTitles)> projects,
        CancellationToken cancellationToken)
    {
        var rows = await db.Reflections
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.FamilyId == familyId)
            .OrderBy(r => r.UpdatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);

        // A reflection has no child id of its own: its child is the assignment's child. One whose project can no longer be read
        // (its Quest is unreadable) still belongs in the export, so it goes in a family-level list instead of being dropped.
        var unlinked = new List<ExportedReflection>();
        foreach (var group in rows.GroupBy(r => projects.TryGetValue(r.AssignmentId, out var p) ? p.ChildId : (Guid?)null))
        {
            var items = group.Select(r => new ExportedReflection(r.AssignmentId, r.MissionKey, r.Text, r.UpdatedAt)).ToList();
            if (group.Key is { } childId)
            {
                writer.AddChildSection(childId, "reflections", items);
            }
            else
            {
                unlinked.AddRange(items);
            }
        }

        if (unlinked.Count > 0)
        {
            writer.AddSection("otherReflections", unlinked);
        }
    }

    private async Task ExportConfirmationsAsync(Guid familyId, IFamilyExportWriter writer, CancellationToken cancellationToken)
    {
        var rows = await db.MissionConfirmations
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.FamilyId == familyId)
            .OrderBy(c => c.ConfirmedAt)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        foreach (var group in rows.GroupBy(c => c.ChildId))
        {
            writer.AddChildSection(
                group.Key,
                "missionConfirmations",
                group.Select(c => new ExportedConfirmation(c.AssignmentId, c.MissionKey, c.Pillar, c.ConfirmedAt)).ToList());
        }
    }
}
