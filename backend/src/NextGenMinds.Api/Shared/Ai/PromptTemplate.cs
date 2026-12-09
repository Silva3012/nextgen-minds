using System.Text.RegularExpressions;

namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// A versioned prompt file, split into named sections by marker lines such as <c>&lt;!-- system --&gt;</c>.
/// Placeholders look like <c>{{name}}</c>. Text before the first marker is a human title and is ignored.
/// </summary>
public sealed partial class PromptTemplate
{
    private readonly IReadOnlyDictionary<string, string> _sections;

    private PromptTemplate(string name, string version, IReadOnlyDictionary<string, string> sections)
    {
        Name = name;
        Version = version;
        _sections = sections;
    }

    /// <summary>Folder name, for example <c>quest-generator</c>.</summary>
    public string Name { get; }

    /// <summary>File name without extension, for example <c>v1</c>. Logged with every call.</summary>
    public string Version { get; }

    public static PromptTemplate Parse(string name, string version, string text)
    {
        var sections = new Dictionary<string, string>(StringComparer.Ordinal);
        string? current = null;
        var buffer = new List<string>();

        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var marker = MarkerPattern().Match(line);
            if (marker.Success)
            {
                Flush();
                current = marker.Groups["name"].Value;
                buffer.Clear();
            }
            else if (current is not null)
            {
                buffer.Add(line);
            }
        }

        Flush();
        return new PromptTemplate(name, version, sections);

        void Flush()
        {
            if (current is not null)
            {
                sections[current] = string.Join('\n', buffer).Trim();
            }
        }
    }

    /// <summary>
    /// Fills one section. A placeholder with no value is a programming error (the prompt and the code disagree),
    /// so it throws instead of sending a half-filled prompt to the model.
    /// </summary>
    public string Render(string section, IReadOnlyDictionary<string, string> values)
    {
        if (!_sections.TryGetValue(section, out var text))
        {
            throw new InvalidOperationException($"Prompt {Name}/{Version} has no '{section}' section.");
        }

        // One pass, so a value that contains "{{x}}" is never expanded again.
        return PlaceholderPattern().Replace(text, match =>
            values.TryGetValue(match.Groups["key"].Value, out var value)
                ? value
                : throw new InvalidOperationException(
                    $"Prompt {Name}/{Version} section '{section}' needs a value for '{match.Groups["key"].Value}'."));
    }

    [GeneratedRegex(@"^<!--\s*(?<name>[A-Za-z][A-Za-z0-9_-]*)\s*-->\s*$")]
    private static partial Regex MarkerPattern();

    [GeneratedRegex(@"\{\{\s*(?<key>[A-Za-z][A-Za-z0-9_]*)\s*\}\}")]
    private static partial Regex PlaceholderPattern();
}
