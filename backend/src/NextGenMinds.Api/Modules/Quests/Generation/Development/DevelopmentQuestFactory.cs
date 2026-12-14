using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Modules.Quests.Validation;
using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.Api.Modules.Quests.Generation.Development;

/// <summary>
/// Builds the known-good sample Quest the development provider returns (one of <see cref="DevelopmentSamples"/>, chosen by <see cref="DevelopmentSampleSelector"/>), shaped to the request:
/// same interests, sessions and minutes. Missions are half a session long, so two share a session and any request of three sessions or more fits.
/// </summary>
internal static class DevelopmentQuestFactory
{
    public static Quest Create(QuestDraftRequest request)
    {
        var sample = DevelopmentSampleSelector.Select(request.Interests);
        var minutes = Math.Max(1, request.MinutesPerSession / 2);

        return new Quest(
            SchemaVersion: QuestParser.CurrentSchemaVersion,
            Title: sample.Title,
            DrivingQuestion: sample.DrivingQuestion,
            AgeBand: request.AgeBand,
            Language: QuestLanguage.English,
            Interests: request.Interests,
            Sessions: request.Sessions,
            MinutesPerSession: request.MinutesPerSession,
            Materials: sample.Materials,
            EstimatedTotalCostZar: sample.EstimatedTotalCostZar,
            AdultSteps: sample.AdultSteps,
            SafetyNotes: sample.SafetyNotes,
            Missions: [.. sample.Missions.Select((m, i) =>
                new Mission($"m{i + 1}", i + 1, m.Pillar, m.Title, m.Steps, m.EvidencePrompt, m.Skills, minutes, m.CoachQuestion))],
            Show: sample.Show);
    }
}
