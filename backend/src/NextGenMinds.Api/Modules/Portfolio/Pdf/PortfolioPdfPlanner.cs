using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Projects;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>
/// Applies the PDF limits: the newest <see cref="PortfolioPdfLimits.MaxProjects"/> projects, and at most
/// <see cref="PortfolioPdfLimits.MaxPhotos"/> photos (up to three per mission, oldest first within a mission, newest project first).
/// Pure, so it needs no storage or database to test.
/// </summary>
public static class PortfolioPdfPlanner
{
    public static PdfSelection Select(IReadOnlyList<ChildProject> projects, IReadOnlyList<ReadyEvidence> evidence)
    {
        var newestFirst = projects.OrderByDescending(p => p.LastActivityAt).ThenBy(p => p.AssignmentId).ToList();
        var kept = newestFirst.Take(PortfolioPdfLimits.MaxProjects).ToList();
        var photosByMission = evidence
            .Where(e => e.Kind == EvidenceKind.Photo)
            .ToLookup(e => (e.AssignmentId, e.MissionKey));

        var photos = new List<ReadyEvidence>();
        var photosTrimmed = false;
        foreach (var mission in kept.SelectMany(p => p.Missions.Select(m => (p.AssignmentId, m.Key))))
        {
            var candidates = photosByMission[mission].OrderBy(e => e.CreatedAt).ThenBy(e => e.Id).Take(PortfolioPdfLimits.MaxPhotosPerMission);
            foreach (var photo in candidates)
            {
                if (photos.Count >= PortfolioPdfLimits.MaxPhotos)
                {
                    photosTrimmed = true;
                }
                else
                {
                    photos.Add(photo);
                }
            }
        }

        return new PdfSelection(kept, photos, newestFirst.Count > kept.Count, photosTrimmed);
    }
}
