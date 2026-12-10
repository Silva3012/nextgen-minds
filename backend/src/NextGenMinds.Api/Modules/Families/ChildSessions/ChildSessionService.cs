using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.ChildSessions;

/// <summary>Checks a child's PIN (with lockout) and reads the current child session. Children are found through the tenant filter.</summary>
public sealed partial class ChildSessionService(
    AppDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher<Child> pinHasher,
    ChildSessionCookie cookie,
    TimeProvider timeProvider,
    ILogger<ChildSessionService> logger)
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(10);

    public async Task<Result<ChildSession, ChildSessionFailure>> LogInAsync(
        ChildSessionRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.FamilyId is not { } familyId)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.NotSignedIn);
        }

        // The tenant filter limits this to the adult's family: another family's child is simply not found.
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == request.ChildId, cancellationToken);
        if (child is null)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.ChildNotFound);
        }

        var now = timeProvider.GetUtcNow();
        if (child.PinLockedUntil is { } lockedUntil && lockedUntil > now)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.Locked(lockedUntil));
        }

        var verdict = string.IsNullOrEmpty(request.Pin)
            ? PasswordVerificationResult.Failed
            : pinHasher.VerifyHashedPassword(child, child.PinHash, request.Pin);
        if (verdict == PasswordVerificationResult.Failed)
        {
            return await RecordWrongPinAsync(child, now, cancellationToken);
        }

        if (verdict == PasswordVerificationResult.SuccessRehashNeeded)
        {
            child.PinHash = pinHasher.HashPassword(child, request.Pin!);
        }

        child.FailedPinAttempts = 0;
        child.PinLockedUntil = null;
        await db.SaveChangesAsync(cancellationToken);

        await cookie.IssueAsync(child.Id, familyId);
        LogLoggedIn(child.Id, familyId);
        return Result<ChildSession, ChildSessionFailure>.Success(ToSession(child));
    }

    public async Task<Result<ChildSession, ChildSessionFailure>> GetCurrentAsync(CancellationToken cancellationToken)
    {
        if (currentUser.ChildId is not { } childId)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.NotSignedIn);
        }

        var session = await db.Children
            .AsNoTracking()
            .Where(c => c.Id == childId)
            .Select(c => new ChildSession(c.Id, c.DisplayName, c.Avatar))
            .FirstOrDefaultAsync(cancellationToken);
        return session is null
            ? Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.NotSignedIn)
            : Result<ChildSession, ChildSessionFailure>.Success(session);
    }

    public Task EndAsync() => cookie.ClearAsync();

    private async Task<Result<ChildSession, ChildSessionFailure>> RecordWrongPinAsync(
        Child child,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        // Increment in SQL so two parallel guesses both count.
        await db.Children
            .Where(c => c.Id == child.Id)
            .ExecuteUpdateAsync(
                set => set.SetProperty(c => c.FailedPinAttempts, c => c.FailedPinAttempts + 1),
                cancellationToken);
        var failed = await db.Children
            .AsNoTracking()
            .Where(c => c.Id == child.Id)
            .Select(c => c.FailedPinAttempts)
            .FirstAsync(cancellationToken);

        if (failed < MaxFailedAttempts)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(
                ChildSessionFailure.WrongPin(MaxFailedAttempts - failed));
        }

        var until = now + LockDuration;
        await db.Children
            .Where(c => c.Id == child.Id)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(c => c.FailedPinAttempts, 0)
                    .SetProperty(c => c.PinLockedUntil, until),
                cancellationToken);
        LogLocked(child.Id);
        return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.Locked(until));
    }

    private static ChildSession ToSession(Child child) => new(child.Id, child.DisplayName, child.Avatar);

    [LoggerMessage(Level = LogLevel.Information, Message = "Child {ChildId} of family {FamilyId} logged in")]
    private partial void LogLoggedIn(Guid childId, Guid familyId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Child {ChildId} is locked after too many wrong PINs")]
    private partial void LogLocked(Guid childId);
}
