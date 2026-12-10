using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;
using Npgsql;

namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>Adds and lists the signed-in family's children. Reads are filtered by family; writes take the family from <see cref="ICurrentUser"/>.</summary>
public sealed partial class ChildrenService(
    AppDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher<Child> pinHasher,
    TimeProvider timeProvider,
    ILogger<ChildrenService> logger)
{
    public const int MaxChildrenPerFamily = 6;

    private const string _uniqueViolation = "23505";
    private const string _nameIndex = "IX_Children_FamilyId_NormalizedDisplayName";

    public async Task<Result<ChildSummary, ChildFailure>> AddChildAsync(
        AddChildRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.FamilyId is not { } familyId)
        {
            return Result<ChildSummary, ChildFailure>.Failure(ChildFailure.NoFamily);
        }

        var fieldErrors = ChildValidator.Validate(request);
        if (fieldErrors.Count > 0)
        {
            return Result<ChildSummary, ChildFailure>.Failure(ChildFailure.Invalid(fieldErrors));
        }

        // The query filter limits both checks to the signed-in family.
        if (await db.Children.CountAsync(cancellationToken) >= MaxChildrenPerFamily)
        {
            return Result<ChildSummary, ChildFailure>.Failure(ChildFailure.LimitReached);
        }

        var name = request.DisplayName.Trim().Normalize(NormalizationForm.FormC);
        var normalized = Normalize(name);
        if (await db.Children.AnyAsync(c => c.NormalizedDisplayName == normalized, cancellationToken))
        {
            return Result<ChildSummary, ChildFailure>.Failure(ChildFailure.NameTaken);
        }

        var child = new Child
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            DisplayName = name,
            NormalizedDisplayName = normalized,
            Avatar = request.Avatar,
            AgeBand = request.AgeBand,
            PinHash = string.Empty,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        child.PinHash = pinHasher.HashPassword(child, request.Pin);
        db.Children.Add(child);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: _uniqueViolation, ConstraintName: _nameIndex })
        {
            // Two adds with the same name at the same moment: the unique index decides.
            return Result<ChildSummary, ChildFailure>.Failure(ChildFailure.NameTaken);
        }

        LogChildAdded(child.Id, familyId);
        return Result<ChildSummary, ChildFailure>.Success(ToSummary(child));
    }

    public async Task<IReadOnlyList<ChildSummary>> ListChildrenAsync(CancellationToken cancellationToken) =>
        await db.Children
            .AsNoTracking()
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Select(c => new ChildSummary(c.Id, c.DisplayName, c.Avatar, c.AgeBand, c.CreatedAt))
            .ToListAsync(cancellationToken);

    internal static string Normalize(string trimmedName) => trimmedName.ToUpperInvariant();

    private static ChildSummary ToSummary(Child child) =>
        new(child.Id, child.DisplayName, child.Avatar, child.AgeBand, child.CreatedAt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Child {ChildId} added to family {FamilyId}")]
    private partial void LogChildAdded(Guid childId, Guid familyId);
}
