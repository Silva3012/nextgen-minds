using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Shared.Persistence;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>Portfolio's answer to Missions' Finish rule: a mission needs at least one confirmed (Ready) photo or voice note.</summary>
public sealed class EvidenceFinishCheck(AppDbContext db) : IMissionEvidence
{
    public Task<bool> HasEvidenceAsync(Guid assignmentId, string missionKey, CancellationToken cancellationToken) =>
        db.Evidence
            .AsNoTracking()
            .AnyAsync(
                e => e.AssignmentId == assignmentId && e.MissionKey == missionKey && e.Status == EvidenceStatus.Ready,
                cancellationToken);
}
