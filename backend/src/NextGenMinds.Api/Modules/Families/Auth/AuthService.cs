using Microsoft.AspNetCore.Identity;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Modules.Families.KidMode;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Outcomes;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>Sign-in, sign-out and "who am I" for adults.</summary>
public sealed partial class AuthService(
    UserManager<Adult> userManager,
    SignInManager<Adult> signInManager,
    ICurrentUser currentUser,
    ChildSessionCookie childSessionCookie,
    KidModeCookie kidModeCookie,
    ILogger<AuthService> logger)
{
    public async Task<Result<AdultSession, AuthFailure>> SignInAsync(SignInRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return Result<AdultSession, AuthFailure>.Failure(AuthFailure.InvalidCredentials);
        }

        var adult = await userManager.FindByEmailAsync(request.Email.Trim());
        if (adult is null)
        {
            return Result<AdultSession, AuthFailure>.Failure(AuthFailure.InvalidCredentials);
        }

        var check = await signInManager.CheckPasswordSignInAsync(adult, request.Password, lockoutOnFailure: true);
        if (check.IsLockedOut)
        {
            LogLockedOut(adult.Id);
            return Result<AdultSession, AuthFailure>.Failure(AuthFailure.LockedOut);
        }

        if (!check.Succeeded)
        {
            return Result<AdultSession, AuthFailure>.Failure(AuthFailure.InvalidCredentials);
        }

        // A grown-up signing in again ends any child session and kid mode on this browser.
        await childSessionCookie.ClearAsync();
        await kidModeCookie.ClearAsync();
        await signInManager.SignInAsync(adult, isPersistent: true);
        return Result<AdultSession, AuthFailure>.Success(ToSession(adult));
    }

    public async Task SignOutAsync()
    {
        // Changing the stamp invalidates every copy of the cookie, not just this browser's.
        if (currentUser.AdultId is { } adultId
            && await userManager.FindByIdAsync(adultId.ToString()) is { } adult)
        {
            await userManager.UpdateSecurityStampAsync(adult);
        }

        await signInManager.SignOutAsync();
        await childSessionCookie.ClearAsync();
        await kidModeCookie.ClearAsync();
    }

    public async Task<Result<AdultSession, AuthFailure>> GetSessionAsync()
    {
        if (currentUser.AdultId is not { } adultId)
        {
            return Result<AdultSession, AuthFailure>.Failure(AuthFailure.NotSignedIn);
        }

        var adult = await userManager.FindByIdAsync(adultId.ToString());
        return adult is null
            ? Result<AdultSession, AuthFailure>.Failure(AuthFailure.NotSignedIn)
            : Result<AdultSession, AuthFailure>.Success(ToSession(adult));
    }

    private static AdultSession ToSession(Adult adult) => new(adult.Id, adult.FamilyId, adult.DisplayName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Adult {AdultId} is locked out")]
    private partial void LogLockedOut(Guid adultId);
}
