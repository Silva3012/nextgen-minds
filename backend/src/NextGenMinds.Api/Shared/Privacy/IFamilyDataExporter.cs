namespace NextGenMinds.Api.Shared.Privacy;

/// <summary>
/// What one module adds to "download everything we hold about my family" (D-031). A module reads only its own tables and
/// hands plain data to the writer; it never reads another module's tables. Insights has nothing to export, so it does not
/// implement this.
/// </summary>
public interface IFamilyDataExporter
{
    Task ExportAsync(Guid familyId, IFamilyExportWriter writer, CancellationToken cancellationToken);
}
