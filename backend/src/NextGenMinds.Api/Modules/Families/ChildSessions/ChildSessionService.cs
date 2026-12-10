using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.KidMode;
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
    KidModeCookie kidModeCookie,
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

        var now = timeProvider.GetUtcNow();

        // The tenant filter limits this to the adult's family: another family's child is simply not found.
        var claim = await ClaimAttemptAsync(request.ChildId, now, cancellationToken);
        if (claim is null)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.ChildNotFound);
        }

        if (claim.LockedUntil is { } lockedUntil)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.Locked(lockedUntil));
        }

        var child = claim.Child;
        var verdict = IsWellFormedPin(request.Pin)
            ? pinHasher.VerifyHashedPassword(child, child.PinHash, request.Pin!)
            : PasswordVerificationResult.Failed;
        if (verdict == PasswordVerificationResult.Failed)
        {
            return await RecordWrongPinAsync(child.Id, claim.Attempts, now, cancellationToken);
        }

        // Clears the count only if no lock was set after our claim; a lock set by a racing request stays.
        await db.Children
            .Where(c => c.Id == child.Id && (c.PinLockedUntil == null || c.PinLockedUntil <= now))
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(c => c.FailedPinAttempts, 0)
                    .SetProperty(c => c.PinLockedUntil, (DateTimeOffset?)null),
                cancellationToken);

        if (verdict == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var rehashed = pinHasher.HashPassword(child, request.Pin!);
            var checkedHash = child.PinHash;

            // Compare-and-swap: if a parent set a new PIN since this attempt read the row, leave theirs in place.
            await db.Children
                .Where(c => c.Id == child.Id && c.PinHash == checkedHash)
                .ExecuteUpdateAsync(set => set.SetProperty(c => c.PinHash, rehashed), cancellationToken);
        }

        await cookie.IssueAsync(child.Id, familyId);
        if (currentUser.AdultId is { } adultId)
        {
            // A child logging in also turns kid mode on, for a parent who typed the URL.
            await kidModeCookie.IssueAsync(familyId, adultId);
        }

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

    /// <summary>The family's children as the picker shows them, in the same order as <c>GET /children</c>. The tenant filter scopes it.</summary>
    public async Task<IReadOnlyList<ChildChoice>> ListChoicesAsync(CancellationToken cancellationToken) =>
        await db.Children
            .AsNoTracking()
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Select(c => new ChildChoice(c.Id, c.DisplayName, c.Avatar))
            .ToListAsync(cancellationToken);

    // Ends the child session only; kid mode stays on until the adult signs in again.
    public Task EndAsync() => cookie.ClearAsync();

    /// <summary>
    /// Takes one of the child's attempts before the (slow) PIN check, under a row lock, so parallel requests cannot
    /// each get a free guess. Returns null when the child is not in the family.
    /// </summary>
    private async Task<AttemptClaim?> ClaimAttemptAsync(Guid childId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var child = await db.Children
            .FromSql($"""SELECT * FROM families."Children" WHERE "Id" = {childId} FOR UPDATE""")
            .FirstOrDefaultAsync(cancellationToken);
        if (child is null)
        {
            db.ChangeTracker.Clear();
            return null;
        }

        if (child.PinLockedUntil is { } lockedUntil)
        {
            if (lockedUntil > now)
            {
                db.ChangeTracker.Clear();
                return new AttemptClaim(child, 0, lockedUntil);
            }

            // The lock has run out: the counter was zeroed when it was set, so a fresh window starts here.
            child.PinLockedUntil = null;
            child.FailedPinAttempts = 0;
        }

        if (child.FailedPinAttempts >= MaxFailedAttempts)
        {
            // Attempts are used up but no lock is stored (the request that took the last one never wrote it).
            // Set the lock here, in the same transaction, so the state always reaches an expiring lock.
            var until = now + LockDuration;
            child.PinLockedUntil = until;
            child.FailedPinAttempts = 0;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            db.ChangeTracker.Clear();
            LogLocked(childId);
            return new AttemptClaim(child, 0, until);
        }

        child.FailedPinAttempts++;
        var attempts = child.FailedPinAttempts;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.ChangeTracker.Clear();
        return new AttemptClaim(child, attempts, null);
    }

    private async Task<Result<ChildSession, ChildSessionFailure>> RecordWrongPinAsync(
        Guid childId,
        int claimedAttempts,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (claimedAttempts < MaxFailedAttempts)
        {
            return Result<ChildSession, ChildSessionFailure>.Failure(
                ChildSessionFailure.WrongPin(MaxFailedAttempts - claimedAttempts));
        }

        var until = now + LockDuration;
        await db.Children
            .Where(c => c.Id == childId && c.PinLockedUntil == null && c.FailedPinAttempts >= MaxFailedAttempts)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(c => c.FailedPinAttempts, 0)
                    .SetProperty(c => c.PinLockedUntil, until),
                CancellationToken.None);
        LogLocked(childId);
        return Result<ChildSession, ChildSessionFailure>.Failure(ChildSessionFailure.Locked(until));
    }

    private static bool IsWellFormedPin(string? pin) =>
        pin is { Length: 4 } && pin.All(char.IsAsciiDigit);

    private sealed record AttemptClaim(Child Child, int Attempts, DateTimeOffset? LockedUntil);

    private static ChildSession ToSession(Child child) => new(child.Id, child.DisplayName, child.Avatar);

    [LoggerMessage(Level = LogLevel.Information, Message = "Child {ChildId} of family {FamilyId} logged in")]
    private partial void LogLoggedIn(Guid childId, Guid familyId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Child {ChildId} is locked after too many wrong PINs")]
    private partial void LogLocked(Guid childId);
}
