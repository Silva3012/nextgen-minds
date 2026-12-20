using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Modules.Families.KidMode;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Privacy;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>
/// Export and delete for the signed-in family (D-031). It only coordinates: each module's contributor does the work on its own
/// tables. The family id always comes from the signed-in adult, never from the request.
/// </summary>
public sealed partial class FamilyPrivacyService(
    AppDbContext db,
    ICurrentUser currentUser,
    UserManager<Adult> userManager,
    SignInManager<Adult> signInManager,
    IEnumerable<IFamilyDataExporter> exporters,
    IEnumerable<IFamilyDataEraser> erasers,
    IEnumerable<IFamilyFileEraser> fileErasers,
    ChildSessionCookie childSessionCookie,
    KidModeCookie kidModeCookie,
    TimeProvider timeProvider,
    ILogger<FamilyPrivacyService> logger)
{
    /// <summary>Writes the family's ZIP to <paramref name="output"/> as it goes. The caller has checked that an adult is signed in.</summary>
    public async Task ExportAsync(Stream output, CancellationToken cancellationToken)
    {
        var familyId = currentUser.FamilyId
            ?? throw new InvalidOperationException("Export needs a signed-in family; the endpoint's policy guarantees one.");

        await using var writer = await ZipFamilyExportWriter.CreateAsync(output, cancellationToken);
        foreach (var exporter in exporters)
        {
            await exporter.ExportAsync(familyId, writer, cancellationToken);
        }

        await writer.WriteFamilyJsonAsync(timeProvider.GetUtcNow(), cancellationToken);
        LogExported(familyId, writer.ChildCount, writer.FileCount, writer.MissingFileCount, writer.UnlistedChildSectionCount);
    }

    public async Task<Result<DeletedFamily, DeleteFamilyFailure>> DeleteAsync(
        DeleteFamilyRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.FamilyId is not { } familyId
            || currentUser.AdultId is not { } adultId
            || await userManager.FindByIdAsync(adultId.ToString()) is not { } adult)
        {
            return Result<DeletedFamily, DeleteFamilyFailure>.Failure(DeleteFamilyFailure.NotSignedIn);
        }

        var errors = new Dictionary<string, string[]>();
        var codes = new Dictionary<string, string>();
        if (!DeleteFamilyFields.IsConfirmed(request.Confirmation))
        {
            errors[DeleteFamilyFields.Confirmation] = [$"Type the word {DeleteFamilyFields.ConfirmationWord} to confirm."];
            codes[DeleteFamilyFields.Confirmation] = DeleteFamilyFields.ConfirmationMismatch;
        }

        // The same lockout as sign-in: a stolen cookie cannot be used to guess the password here.
        var check = string.IsNullOrEmpty(request.Password)
            ? SignInResult.Failed
            : await signInManager.CheckPasswordSignInAsync(adult, request.Password, lockoutOnFailure: true);
        if (check.IsLockedOut)
        {
            return Result<DeletedFamily, DeleteFamilyFailure>.Failure(DeleteFamilyFailure.LockedOut);
        }

        if (!check.Succeeded)
        {
            errors[DeleteFamilyFields.Password] = ["That password is not right."];
            codes[DeleteFamilyFields.Password] = DeleteFamilyFields.PasswordIncorrect;
        }

        if (errors.Count > 0)
        {
            return Result<DeletedFamily, DeleteFamilyFailure>.Failure(DeleteFamilyFailure.Invalid(errors, codes));
        }

        // Files first, and each module's file removal is idempotent: if a later step fails, the family still exists, the
        // adult can sign in and delete again, and the files already gone are simply skipped.
        var fileCount = 0;
        foreach (var fileEraser in fileErasers)
        {
            fileCount += await fileEraser.DeleteFilesAsync(familyId, cancellationToken);
        }

        // Then every row in one transaction: all of it or none of it.
        var rowCount = 0;
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            foreach (var eraser in erasers.OrderBy(e => e.Order))
            {
                rowCount += await eraser.DeleteRowsAsync(familyId, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        await signInManager.SignOutAsync();
        await childSessionCookie.ClearAsync();
        await kidModeCookie.ClearAsync();

        // A log line only. A FamilyDeleted usage event would carry the id of the family we just removed (D-031).
        LogDeleted(familyId, rowCount, fileCount);
        return Result<DeletedFamily, DeleteFamilyFailure>.Success(new DeletedFamily(rowCount, fileCount));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Family {FamilyId} exported: {ChildCount} children, {FileCount} files, {MissingCount} missing, {UnlistedCount} sections for unlisted children")]
    private partial void LogExported(Guid familyId, int childCount, int fileCount, int missingCount, int unlistedCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Family {FamilyId} deleted: {RowCount} rows, {BlobCount} files")]
    private partial void LogDeleted(Guid familyId, int rowCount, int blobCount);
}
