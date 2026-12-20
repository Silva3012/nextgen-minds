using System.Text.Json;
using System.Text.Json.Serialization;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>
/// Gathers what the modules contribute and shapes <c>family.json</c>. It knows nothing about ZIP files, so it can be tested
/// alone. The document: <c>exportVersion</c>, <c>exportedAt</c>, the family-level sections, <c>children</c> (profile plus each
/// module's sections for that child) and <c>missingFiles</c>. Property names are camelCase and stable; a change to their
/// meaning bumps <see cref="ExportVersion"/>.
/// Modules can call in any order: a child's sections are kept by child id and joined to the child when the JSON is written,
/// so the export does not depend on the order the modules are registered in.
/// </summary>
public sealed class FamilyExportCollector
{
    public const int ExportVersion = 1;

    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly Dictionary<string, object?> _sections = [];
    private readonly List<ExportChild> _children = [];
    private readonly Dictionary<Guid, Dictionary<string, object?>> _childSections = [];
    private readonly List<string> _missingFiles = [];

    public int ChildCount => _children.Count;

    public int MissingFileCount => _missingFiles.Count;

    /// <summary>Child sections for a child that was never listed (for example one added while the export ran). Left out, but counted for the log.</summary>
    public int UnlistedChildSectionCount => _childSections
        .Where(pair => !_children.Exists(child => child.Id == pair.Key))
        .Sum(pair => pair.Value.Count);

    public void AddSection(string name, object? value)
    {
        if (!_sections.TryAdd(name, value))
        {
            throw new InvalidOperationException($"The export already has a section named '{name}'.");
        }
    }

    public void AddChild(ExportChild child)
    {
        if (_children.Exists(existing => existing.Id == child.Id))
        {
            throw new InvalidOperationException("The export already lists this child.");
        }

        _children.Add(child);
    }

    public void AddChildSection(Guid childId, string name, object? value)
    {
        if (!_childSections.TryGetValue(childId, out var sections))
        {
            sections = [];
            _childSections[childId] = sections;
        }

        if (!sections.TryAdd(name, value))
        {
            throw new InvalidOperationException($"The child already has a section named '{name}'.");
        }
    }

    public void ReportMissingFile(string path) => _missingFiles.Add(path);

    public string ToJson(DateTimeOffset exportedAt)
    {
        var document = new Dictionary<string, object?>
        {
            ["exportVersion"] = ExportVersion,
            ["exportedAt"] = exportedAt,
        };
        foreach (var (name, value) in _sections)
        {
            document[name] = value;
        }

        document["children"] = _children
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Select(ChildEntry)
            .ToList();
        document["missingFiles"] = _missingFiles.Order(StringComparer.Ordinal).ToList();
        return JsonSerializer.Serialize(document, _json);
    }

    private Dictionary<string, object?> ChildEntry(ExportChild child)
    {
        var entry = new Dictionary<string, object?>
        {
            ["id"] = child.Id,
            ["displayName"] = child.DisplayName,
            ["avatar"] = child.Avatar,
            ["ageBand"] = child.AgeBand,
            ["createdAt"] = child.CreatedAt,
        };
        if (_childSections.TryGetValue(child.Id, out var sections))
        {
            foreach (var (name, value) in sections)
            {
                entry[name] = value;
            }
        }

        return entry;
    }
}
