
using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.Api.Modules.Quests.Review;

/// <summary>Body of <c>GET /quests/{id}</c>: what the child reads on the "Your project idea" screen.</summary>
/// <param name="Id">The Quest id.</param>
/// <param name="Status">Draft, AwaitingApproval or Replaced. The page offers its two buttons only while Draft.</param>
/// <param name="Title">The project's name.</param>
/// <param name="DrivingQuestion">The question the project answers.</param>
/// <param name="Interests">The words for the interests the child picked, for example "Football". Never the child's own typed words.</param>
/// <param name="HasNoticedText">True when the child also typed "something you noticed". The text itself is not sent back.</param>
/// <param name="Sessions">How many sessions the project fits in.</param>
/// <param name="MinutesPerSession">Length of one session in minutes.</param>
/// <param name="Missions">Every mission in order, the final Show mission last.</param>
/// <param name="Show">The final Show mission.</param>
/// <param name="Materials">The names of what the child needs, in the order the Quest lists them.</param>
/// <param name="EstimatedTotalCostZar">Rough cost of the materials in rand.</param>
/// <param name="AdultSteps">What an adult helps with.</param>
/// <param name="SafetyNotes">What to be careful about.</param>
public sealed record QuestView(
    Guid Id,
    QuestStatus Status,
    string Title,
    string DrivingQuestion,
    IReadOnlyList<string> Interests,
    bool HasNoticedText,
    int Sessions,
    int MinutesPerSession,
    IReadOnlyList<QuestMissionView> Missions,
    QuestShowView Show,
    IReadOnlyList<string> Materials,
    decimal EstimatedTotalCostZar,
    IReadOnlyList<string> AdultSteps,
    IReadOnlyList<string> SafetyNotes);
