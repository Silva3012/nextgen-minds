using NextGenMinds.Api.Modules.Families.Auth;
using NextGenMinds.Api.Modules.Families.Children;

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
                    : Results.ValidationProblem(
                        result.Error.FieldErrors.ToDictionary(pair => pair.Key, pair => pair.Value));
            })
            .WithName("SignUp")
            .Produces<AdultSession>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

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
            .WithName("SignIn")
            .Produces<AdultSession>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status423Locked);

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
            .RequireAuthorization()
            .WithName("GetMe")
            .Produces<AdultSession>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapChildrenEndpoints();

        return app;
    }

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
