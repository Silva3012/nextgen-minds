using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Persistence;
using Npgsql;

namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>Creates a family and its first adult in one transaction, then signs the adult in.</summary>
public sealed partial class SignUpService(
    AppDbContext db,
    UserManager<Adult> userManager,
    SignInManager<Adult> signInManager,
    TimeProvider timeProvider,
    ILogger<SignUpService> logger)
{
    private const string _uniqueViolation = "23505";

    public async Task<Result<AdultSession, SignUpFailure>> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken)
    {
        var fieldErrors = SignUpValidator.Validate(request);
        if (fieldErrors.Count > 0)
        {
            return Result<AdultSession, SignUpFailure>.Failure(SignUpFailure.Invalid(fieldErrors));
        }

        var now = timeProvider.GetUtcNow();
        var email = request.Email.Trim();
        var family = new Family { Id = Guid.NewGuid(), CreatedAt = now };
        var adult = new Adult
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            UserName = email,
            Email = email,
            DisplayName = request.Name.Trim(),
            ConsentGivenAt = now,
            ConsentVersion = ConsentVersions.Current,
        };

        // UserManager saves through the same scoped context, so the family and the adult go in one SaveChanges
        // (one transaction). If the adult is rejected nothing has been saved and the scope drops the family.
        db.Families.Add(family);

        IdentityResult created;
        try
        {
            created = await userManager.CreateAsync(adult, request.Password);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: _uniqueViolation })
        {
            // Two sign-ups with the same email at the same moment: the database index decides.
            return Result<AdultSession, SignUpFailure>.Failure(SignUpFailure.EmailTaken);
        }

        if (!created.Succeeded)
        {
            return Result<AdultSession, SignUpFailure>.Failure(MapIdentityErrors(created.Errors));
        }

        await signInManager.SignInAsync(adult, isPersistent: true);
        LogFamilyCreated(family.Id, adult.Id);

        return Result<AdultSession, SignUpFailure>.Success(new AdultSession(adult.Id, family.Id, adult.DisplayName));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Family {FamilyId} created by adult {AdultId}")]
    private partial void LogFamilyCreated(Guid familyId, Guid adultId);

    private static SignUpFailure MapIdentityErrors(IEnumerable<IdentityError> errors)
    {
        var fieldErrors = new Dictionary<string, List<string>>();
        foreach (var error in errors)
        {
            if (error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName))
            {
                return SignUpFailure.EmailTaken;
            }

            var field = error.Code.StartsWith("Password", StringComparison.Ordinal)
                ? SignUpFields.Password
                : SignUpFields.Email;
            if (!fieldErrors.TryGetValue(field, out var messages))
            {
                messages = [];
                fieldErrors[field] = messages;
            }

            messages.Add(error.Description);
        }

        return SignUpFailure.Invalid(fieldErrors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
    }
}
