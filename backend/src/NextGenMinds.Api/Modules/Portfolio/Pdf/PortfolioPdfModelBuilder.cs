using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Projects;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>Combines loaded data, the selection and the downloaded photo bytes into the plain PDF model. Pure.</summary>
public static class PortfolioPdfModelBuilder
{
    /// <param name="photoBytes">Downloaded photos by evidence id. A photo that is missing or cannot be decoded is simply left out.</param>
    public static PortfolioPdfModel Build(
        PortfolioData data, PdfSelection selection, IReadOnlyDictionary<Guid, byte[]> photoBytes, DateOnly madeOn)
    {
        var evidence = data.Evidence.ToLookup(e => (e.AssignmentId, e.MissionKey));
        var stamps = data.Progress.Badges.Select(b => b.Key).ToHashSet(StringComparer.Ordinal);
        var selectedPhotos = selection.Photos.Select(p => p.Id).ToHashSet();

        var projects = selection.Projects.Select(project =>
        {
            var missions = project.Missions.Select(mission =>
            {
                var files = evidence[(project.AssignmentId, mission.Key)].ToList();
                var photos = files
                    .Where(e => e.Kind == EvidenceKind.Photo && selectedPhotos.Contains(e.Id))
                    .OrderBy(e => e.CreatedAt)
                    .ThenBy(e => e.Id)
                    .Select(e => photoBytes.GetValueOrDefault(e.Id))
                    .OfType<byte[]>()
                    .ToList();
                return new PdfMission(
                    mission.Pillar,
                    mission.Title,
                    mission.CompletedAt is not null,
                    data.Reflections.GetValueOrDefault((project.AssignmentId, mission.Key)),
                    photos,
                    files.Count(e => e.Kind == EvidenceKind.Audio));
            }).ToList();

            return new PdfProject(
                project.QuestTitle,
                project.IsFinished,
                missions.Count(m => m.Done),
                missions.Count,
                stamps.Contains(PortfolioViewBuilder.StampKey(project.AssignmentId)),
                missions);
        }).ToList();

        return new PortfolioPdfModel(
            data.ChildName,
            madeOn,
            data.Progress.Pillars,
            data.Progress.Badges,
            projects,
            selection.OlderProjectsTrimmed,
            selection.PhotosTrimmed);
    }
}
