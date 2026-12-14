using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>A child saves what surprised them on a mission. The text is never logged.</summary>
public sealed partial class ReflectionService(
    AppDbContext db,
    ICurrentUser currentUser,
    IMissionLookup missions,
    EvidenceValidator validator,
    TimeProvider timeProvider,
    ILogger<ReflectionService> logger)
{
    /// <summary>Saves the text for the mission (editable), or clears it when the text is empty.</summary>
    public async Task<Result<bool, EvidenceFailure>> SaveAsync(Guid assignmentId, string missionKey, ReflectionRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.FamilyId is not { } familyId || currentUser.ChildId is null)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.NoChild);
        }

        var position = await missions.FindAsync(assignmentId, missionKey, cancellationToken);
        if (position is null)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.MissionNotFound);
        }

        var validation = validator.ValidateReflection(request);
        if (!validation.IsValid)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.Invalid(validation.Errors, validation.Codes));
        }

        if (!position.IsOpenForEvidence)
        {
            return Result<bool, EvidenceFailure>.Failure(EvidenceFailure.MissionNotOpen);
        }

        if (validation.Text.Length == 0)
        {
            await db.Reflections
                .Where(r => r.AssignmentId == assignmentId && r.MissionKey == missionKey)
                .ExecuteDeleteAsync(cancellationToken);
        }
        else
        {
            // One row per mission (unique index). Upsert in one statement so two quick saves cannot clash.
            var now = timeProvider.GetUtcNow();
            await db.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO portfolio."Reflections" ("Id", "FamilyId", "AssignmentId", "MissionKey", "Text", "UpdatedAt")
                VALUES ({Guid.NewGuid()}, {familyId}, {assignmentId}, {missionKey}, {validation.Text}, {now})
                ON CONFLICT ("AssignmentId", "MissionKey") DO UPDATE SET "Text" = EXCLUDED."Text", "UpdatedAt" = EXCLUDED."UpdatedAt"
                """,
                cancellationToken);
        }

        LogSaved(assignmentId);
        return Result<bool, EvidenceFailure>.Success(true);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "A reflection of assignment {AssignmentId} was saved")]
    private partial void LogSaved(Guid assignmentId);
}
