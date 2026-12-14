namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

public enum EvidenceFailureKind
{
    /// <summary>No child is logged in.</summary>
    NoChild,

    /// <summary>The request body breaks a rule (field errors say which).</summary>
    Validation,

    /// <summary>No such evidence for this child.</summary>
    EvidenceNotFound,

    /// <summary>No such assignment for this child, or no such mission in it.</summary>
    MissionNotFound,

    /// <summary>The mission is not the current one or a finished one, or the project is complete.</summary>
    MissionNotOpen,

    /// <summary>Three photos or two voice notes are already there.</summary>
    LimitReached,

    /// <summary>The file is missing, too big or the wrong type (it is deleted).</summary>
    UploadInvalid,

    /// <summary>Removing this would leave a finished mission without evidence.</summary>
    EvidenceRequired,
}
