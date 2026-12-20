namespace NextGenMinds.Api.Shared.Privacy;

/// <summary>
/// Where modules put the family's data during an export. Sections become properties of <c>family.json</c>; files become entries
/// of the ZIP. The writer owns the ZIP and the JSON, so modules never touch either.
/// </summary>
public interface IFamilyExportWriter
{
    /// <summary>A family-level property of <c>family.json</c>. A name can be added once.</summary>
    void AddSection(string name, object? value);

    /// <summary>Lists a child in <c>family.json</c>. Only Families calls this.</summary>
    void AddChild(ExportChild child);

    /// <summary>A property of one child's entry in <c>family.json</c>. Can come before or after <see cref="AddChild"/>; a child that is never added is left out.</summary>
    void AddChildSection(Guid childId, string name, object? value);

    /// <summary>Streams <paramref name="content"/> into the ZIP as <paramref name="path"/> (forward slashes). Never buffers the whole file.</summary>
    Task AddFileAsync(string path, Stream content, CancellationToken cancellationToken);

    /// <summary>Notes a file that should have been in the ZIP but is gone from storage; listed under <c>missingFiles</c>.</summary>
    void ReportMissingFile(string path);
}
