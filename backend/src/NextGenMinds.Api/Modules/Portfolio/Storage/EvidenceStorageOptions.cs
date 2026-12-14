using System.ComponentModel.DataAnnotations;

namespace NextGenMinds.Api.Modules.Portfolio.Storage;

/// <summary>Settings for Blob Storage. The connection string comes from <c>ConnectionStrings:Blob</c> (a secret outside local development).</summary>
public sealed class EvidenceStorageOptions
{
    public const string SectionName = "Evidence";

    public const string ConnectionStringName = "Blob";

    [Required(AllowEmptyStrings = false)]
    public string ConnectionString { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string ContainerName { get; set; } = "evidence";

    /// <summary>
    /// Browser origins to allow in the storage account's CORS rules when the API first uses storage. Only for local
    /// development (Azurite); in Azure the Bicep template sets the rules. Empty means "leave the rules alone".
    /// </summary>
    public string[] CorsOrigins { get; set; } = [];
}
