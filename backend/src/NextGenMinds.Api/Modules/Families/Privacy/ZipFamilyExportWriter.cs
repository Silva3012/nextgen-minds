using System.IO.Compression;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>
/// The <see cref="IFamilyExportWriter"/> that writes a ZIP to a stream, entry by entry as the modules call it, so a file goes
/// from storage to the response without being held whole in memory. <c>family.json</c> is written last, once every file
/// (and every missing file) is known.
/// </summary>
public sealed class ZipFamilyExportWriter : IFamilyExportWriter, IAsyncDisposable
{
    public const string FamilyJsonName = "family.json";

    private readonly ZipArchive _archive;
    private readonly FamilyExportCollector _collector = new();

    private ZipFamilyExportWriter(ZipArchive archive) => _archive = archive;

    public int FileCount { get; private set; }

    public int ChildCount => _collector.ChildCount;

    public int MissingFileCount => _collector.MissingFileCount;

    public int UnlistedChildSectionCount => _collector.UnlistedChildSectionCount;

    /// <summary>Starts a ZIP on <paramref name="output"/>, which stays open after the writer is disposed. Needs no seeking.</summary>
    public static async Task<ZipFamilyExportWriter> CreateAsync(Stream output, CancellationToken cancellationToken) =>
        new(await ZipArchive.CreateAsync(output, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, cancellationToken));

    public void AddSection(string name, object? value) => _collector.AddSection(name, value);

    public void AddChild(ExportChild child) => _collector.AddChild(child);

    public void AddChildSection(Guid childId, string name, object? value) => _collector.AddChildSection(childId, name, value);

    public void ReportMissingFile(string path) => _collector.ReportMissingFile(path);

    public async Task AddFileAsync(string path, Stream content, CancellationToken cancellationToken)
    {
        // Photos and voice notes are already compressed: store them as they are.
        var entry = _archive.CreateEntry(path, CompressionLevel.NoCompression);
        await using var target = await entry.OpenAsync(cancellationToken);
        await content.CopyToAsync(target, cancellationToken);
        FileCount++;
    }

    /// <summary>Writes <c>family.json</c>, the last entry.</summary>
    public async Task WriteFamilyJsonAsync(DateTimeOffset exportedAt, CancellationToken cancellationToken)
    {
        var entry = _archive.CreateEntry(FamilyJsonName, CompressionLevel.Optimal);
        await using var target = await entry.OpenAsync(cancellationToken);
        await using var writer = new StreamWriter(target, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true);
        await writer.WriteAsync(_collector.ToJson(exportedAt).AsMemory(), cancellationToken);
    }

    public ValueTask DisposeAsync() => _archive.DisposeAsync();
}
