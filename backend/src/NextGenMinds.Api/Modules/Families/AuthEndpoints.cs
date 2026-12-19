using NextGenMinds.Api.Modules.Families.Auth;
using NextGenMinds.Api.Modules.Families.Children;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Modules.Families.KidMode;
using NextGenMinds.Api.Modules.Families.Privacy;
using NextGenMinds.Api.Shared.Http;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.Api.Modules.Families;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapFamiliesEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").WithTags("Auth");

        auth.MapPost("/signup", async (SignUpRequest request, SignUpService signUp, CancellationToken cancellationToken) =>
            {
                var result = await signUp.SignUpAsync(request, cancellationToken);
                if (result.IsSuccess)
                {
                    return Results.Json(result.Value, statusCode: StatusCodes.Status201Created);
                }

                return result.Error.Kind == SignUpFailureKind.EmailTaken
                    ? Problem(
                        StatusCodes.Status409Conflict,
                        "That email already has an account.",
                        AuthErrorCodes.EmailTaken)
                    : ValidationProblems.Create(result.Error.FieldErrors);
            })
            .RequireRateLimiting(RateLimitPolicies.SignIn)
            .WithName("SignUp")
            .Produces<AdultSession>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/signin", async (SignInRequest request, AuthService authService) =>
            {
                var result = await authService.SignInAsync(request);
                if (result.IsSuccess)
                {
                    return Results.Ok(result.Value);
                }

                return result.Error == AuthFailure.LockedOut
                    ? Problem(
                        StatusCodes.Status423Locked,
                        "Too many tries. Please wait a while and try again.",
                        AuthErrorCodes.LockedOut)
                    : Problem(
                        StatusCodes.Status401Unauthorized,
                        "The email or password is not right.",
                        AuthErrorCodes.InvalidCredentials);
            })
            .RequireRateLimiting(RateLimitPolicies.SignIn)
            .WithName("SignIn")
            .Produces<AdultSession>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status423Locked)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/signout", async (AuthService authService) =>
            {
                await authService.SignOutAsync();
                return Results.NoContent();
            })
            .WithName("SignOut")
            .Produces(StatusCodes.Status204NoContent);

        auth.MapGet("/me", async (AuthService authService) =>
            {
                var result = await authService.GetSessionAsync();
                return result.IsSuccess ? Results.Ok(result.Value) : Results.Unauthorized();
            })
            .RequireAuthorization(AuthPolicies.Adult)
            .WithName("GetMe")
            .Produces<AdultSession>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        auth.MapPost("/kid-mode", async (KidModeService service) =>
                (await service.TurnOnAsync()).IsSuccess ? Results.NoContent() : Results.Unauthorized())
            .RequireAuthorization(AuthPolicies.AdultCookie)
            .WithName("TurnOnKidMode")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized);

        MapChildSessionEndpoints(auth);

        app.MapChildrenEndpoints();
        app.MapFamilyPrivacyEndpoints();

        return app;
    }

    private static void MapChildSessionEndpoints(RouteGroupBuilder auth)
    {
        auth.MapPost("/child-session", async (
                ChildSessionRequest request,
                ChildSessionService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.LogInAsync(request, cancellationToken);
                if (result.IsSuccess)
                {
                    return Results.Ok(result.Value);
                }

                var failure = result.Error;
                return failure.Kind switch
                {
                    ChildSessionFailureKind.NotSignedIn => Results.Unauthorized(),
                    ChildSessionFailureKind.ChildNotFound => Problem(
                        StatusCodes.Status404NotFound,
                        "We could not find that child.",
                        ChildSessionErrorCodes.ChildNotFound),
                    ChildSessionFailureKind.WrongPin => Results.Problem(
                        statusCode: StatusCodes.Status401Unauthorized,
                        title: "That PIN is not right.",
                        extensions: new Dictionary<string, object?>
                        {
                            ["code"] = ChildSessionErrorCodes.WrongPin,
                            ["attemptsLeft"] = failure.AttemptsLeft,
                        }),
                    ChildSessionFailureKind.Locked => Results.Problem(
                        statusCode: StatusCodes.Status423Locked,
                        title: "Too many tries. Take a break and try again later.",
                        extensions: new Dictionary<string, object?>
                        {
                            ["code"] = ChildSessionErrorCodes.PinLocked,
                            ["lockedUntil"] = failure.LockedUntil,
                        }),
                    _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
                };
            })
            .RequireAuthorization(AuthPolicies.AdultCookie)
            .RequireRateLimiting(RateLimitPolicies.PinLogin)
            .WithName("CreateChildSession")
            .Produces<ChildSession>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status423Locked)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapGet("/child-session/choices", async (ChildSessionService service, CancellationToken cancellationToken) =>
                Results.Ok(await service.ListChoicesAsync(cancellationToken)))
            .RequireAuthorization(AuthPolicies.AdultCookie)
            .WithName("ListChildChoices")
            .Produces<IReadOnlyList<ChildChoice>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        auth.MapGet("/child-session", async (ChildSessionService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetCurrentAsync(cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Results.Unauthorized();
            })
            .RequireAuthorization(AuthPolicies.Child)
            .WithName("GetChildSession")
            .Produces<ChildSession>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        auth.MapDelete("/child-session", async (ChildSessionService service) =>
            {
                await service.EndAsync();
                return Results.NoContent();
            })
            .WithName("EndChildSession")
            .Produces(StatusCodes.Status204NoContent);
    }

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
