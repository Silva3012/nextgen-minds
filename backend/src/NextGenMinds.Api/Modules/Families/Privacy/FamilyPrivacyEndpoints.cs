using NextGenMinds.Api.Shared.Http;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>Download everything we hold about the family, and delete the family (D-031). Adults only: a child session or kid mode gets a 403.</summary>
public static class FamilyPrivacyEndpoints
{
    public static IEndpointRouteBuilder MapFamilyPrivacyEndpoints(this IEndpointRouteBuilder app)
    {
        var family = app.MapGroup("/families/me")
            .WithTags("Families")
            .RequireAuthorization(AuthPolicies.Adult);

        family.MapGet("/export", (FamilyPrivacyService service, TimeProvider time, HttpContext http) =>
            {
                // It holds children's names and work: never cached.
                http.Response.Headers.CacheControl = "no-store";
                return Results.Stream(
                    output => service.ExportAsync(output, http.RequestAborted),
                    contentType: "application/zip",
                    fileDownloadName: FamilyExportFileName.For(DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime)));
            })
            .RequireRateLimiting(RateLimitPolicies.FamilyExports)
            .WithName("ExportFamily")
            .Produces(StatusCodes.Status200OK, contentType: "application/zip")
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        family.MapPost("/delete", async (DeleteFamilyRequest request, FamilyPrivacyService service, CancellationToken cancellationToken) =>
            {
                var result = await service.DeleteAsync(request, cancellationToken);
                if (result.IsSuccess)
                {
                    return Results.NoContent();
                }

                return result.Error.Kind switch
                {
                    DeleteFamilyFailureKind.NotSignedIn => Results.Unauthorized(),
                    DeleteFamilyFailureKind.LockedOut => Results.Problem(
                        statusCode: StatusCodes.Status423Locked,
                        title: "Too many tries. Please wait a while and try again.",
                        extensions: new Dictionary<string, object?> { ["code"] = Auth.AuthErrorCodes.LockedOut }),
                    _ => ValidationProblems.Create(result.Error.FieldErrors, result.Error.FieldCodes),
                };
            })
            .RequireRateLimiting(RateLimitPolicies.SignIn)
            .WithName("DeleteFamily")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status423Locked)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return app;
    }
}
