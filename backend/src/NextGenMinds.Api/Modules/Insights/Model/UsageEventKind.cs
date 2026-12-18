using System.Text.Json.Serialization;

namespace NextGenMinds.Api.Modules.Insights.Model;

/// <summary>What happened. Stored as text, so adding a value needs no migration.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<UsageEventKind>))]
public enum UsageEventKind
{
    /// <summary>The pipeline made a Quest (the subject is the Quest).</summary>
    QuestGenerated,

    /// <summary>A parent approved a Quest (the subject is the Quest).</summary>
    QuestApproved,

    /// <summary>A parent said no to a Quest (the subject is the Quest).</summary>
    QuestRejected,

    /// <summary>A child finished a mission for the first time (the subject is the assignment).</summary>
    MissionFinished,

    /// <summary>A photo or voice note passed the upload check (the subject is the evidence).</summary>
    EvidenceAdded,

    /// <summary>A child finished the last mission of a project (the subject is the assignment).</summary>
    ProjectFinished,

    /// <summary>A parent rated a finished project for the first time (the subject is the Quest).</summary>
    QuestRated,
}
