using NextGenMinds.Api.Modules.Portfolio.Pdf;

namespace NextGenMinds.Api.Modules.Portfolio.Privacy;

/// <summary>
/// Names the evidence files inside the export ZIP: <c>evidence/&lt;child&gt;/&lt;project&gt;/&lt;mission&gt;-&lt;n&gt;.&lt;ext&gt;</c>. Names come from
/// the child's first name, the Quest title and the mission title (lower-case letters, digits and dashes only), never from a blob
/// name. Two things with the same name get a numeric suffix, so no entry overwrites another. One instance per export.
/// </summary>
public sealed class EvidenceExportPaths
{
    private const int _maxSlugLength = 40;

    private readonly Dictionary<Guid, string> _childFolders = [];
    private readonly HashSet<string> _usedChildFolders = [];
    private readonly Dictionary<(Guid ChildId, Guid AssignmentId), string> _projectFolders = [];
    private readonly Dictionary<Guid, HashSet<string>> _usedProjectFolders = [];
    private readonly Dictionary<(Guid AssignmentId, string MissionKey), string> _missionNames = [];
    private readonly Dictionary<Guid, HashSet<string>> _usedMissionNames = [];
    private readonly Dictionary<(Guid AssignmentId, string MissionKey), int> _fileNumbers = [];

    public string Next(
        Guid childId,
        string childName,
        Guid assignmentId,
        string projectTitle,
        string missionKey,
        string missionTitle,
        string contentType)
    {
        var child = Unique(_childFolders, _usedChildFolders, childId, Slug(childName, "child"));

        if (!_usedProjectFolders.TryGetValue(childId, out var usedProjects))
        {
            usedProjects = [];
            _usedProjectFolders[childId] = usedProjects;
        }

        var project = Unique(_projectFolders, usedProjects, (childId, assignmentId), Slug(projectTitle, "project"));

        if (!_usedMissionNames.TryGetValue(assignmentId, out var usedMissions))
        {
            usedMissions = [];
            _usedMissionNames[assignmentId] = usedMissions;
        }

        var mission = Unique(_missionNames, usedMissions, (assignmentId, missionKey), Slug(missionTitle, Slug(missionKey, "mission")));

        var number = _fileNumbers.GetValueOrDefault((assignmentId, missionKey)) + 1;
        _fileNumbers[(assignmentId, missionKey)] = number;
        return $"evidence/{child}/{project}/{mission}-{number}.{Extension(contentType)}";
    }

    /// <summary>The file extension for an evidence content type (the only types D-028 allows).</summary>
    public static string Extension(string contentType) => contentType.ToLowerInvariant() switch
    {
        "image/jpeg" => "jpg",
        "audio/webm" => "webm",
        "audio/mp4" => "m4a",
        "audio/ogg" => "ogg",
        _ => "bin",
    };

    private static string Slug(string text, string fallback)
    {
        var slug = PortfolioFileName.Slug(text, fallback);
        return slug.Length <= _maxSlugLength ? slug : slug[.._maxSlugLength].TrimEnd('-');
    }

    /// <summary>The name already given to <paramref name="key"/>, or <paramref name="slug"/> (with a suffix if another key took it).</summary>
    private static string Unique<TKey>(Dictionary<TKey, string> given, HashSet<string> used, TKey key, string slug)
        where TKey : notnull
    {
        if (given.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var name = slug;
        for (var suffix = 2; !used.Add(name); suffix++)
        {
            name = $"{slug}-{suffix}";
        }

        given[key] = name;
        return name;
    }
}
