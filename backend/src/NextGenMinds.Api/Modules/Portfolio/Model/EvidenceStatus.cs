namespace NextGenMinds.Api.Modules.Portfolio.Model;

/// <summary>Where an upload is. Stored as text.</summary>
public enum EvidenceStatus
{
    /// <summary>An upload link was given out; the file is not checked yet.</summary>
    Pending,

    /// <summary>The API saw the file in storage and checked its size and type.</summary>
    Ready,
}
