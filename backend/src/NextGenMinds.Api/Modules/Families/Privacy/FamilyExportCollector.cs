using System.Text.Json;
using System.Text.Json.Serialization;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>
/// Gathers what the modules contribute and shapes <c>family.json</c>. It knows nothing about ZIP files, so it can be tested
/// alone. The document: <c>exportVersion</c>, <c>exportedAt</c>, the family-level sections, <c>children</c> (profile plus each
/// module's sections for that child) and <c>missingFiles</c>. Property names are camelCase and stable; a change to their
/// meaning bumps <see cref="ExportVersion"/>.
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

    public void AddSection(string name, object? value)
    {
        if (!_sections.TryAdd(name, value))
        {
            throw new InvalidOperationException($"The export already has a section named '{name}'.");
        }
    }

    public void AddChild(ExportChild child)
    {
        _children.Add(child);
        _childSections[child.Id] = [];
    }

    public void AddChildSection(Guid childId, string name, object? value)
    {
        if (_childSections.TryGetValue(childId, out var sections) && !sections.TryAdd(name, value))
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
        foreach (var (name, value) in _childSections[child.Id])
        {
            entry[name] = value;
        }

        return entry;
    }
}
