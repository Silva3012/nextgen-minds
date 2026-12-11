using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Missions;

public sealed partial class QuestAssignments(
    AppDbContext db,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<QuestAssignments> logger) : IQuestAssignments
{
    public async Task<Guid> CreateAsync(Guid questId, Guid childId, CancellationToken cancellationToken)
    {
        var familyId = currentUser.FamilyId
            ?? throw new InvalidOperationException("An assignment needs a signed-in family.");

        var assignment = new QuestAssignment
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            ChildId = childId,
            QuestId = questId,
            Status = AssignmentStatus.Active,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        db.QuestAssignments.Add(assignment);
        await db.SaveChangesAsync(cancellationToken);

        LogAssigned(assignment.Id, questId);
        return assignment.Id;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Quest {QuestId} assigned ({AssignmentId})")]
    private partial void LogAssigned(Guid assignmentId, Guid questId);
}
