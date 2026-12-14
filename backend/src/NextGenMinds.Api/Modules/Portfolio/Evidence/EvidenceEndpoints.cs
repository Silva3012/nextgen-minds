using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Shared.Http;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// A child's evidence API. Child policy: a child session on top of an adult session of the same family.
/// Upload and confirm are two steps because the file goes straight to Blob Storage, never through the API.
/// </summary>
public static class EvidenceEndpoints
{
    public static IEndpointRouteBuilder MapEvidenceEndpoints(this IEndpointRouteBuilder app)
    {
        var evidence = app.MapGroup("/evidence")
            .WithTags("Evidence")
            .RequireAuthorization(AuthPolicies.Child);

        evidence.MapPost("/upload-url", async (UploadUrlRequest request, EvidenceService service, CancellationToken cancellationToken) =>
            {
                var result = await service.CreateUploadUrlAsync(request, cancellationToken);
                return result.IsSuccess
                    ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
                    : Failed(result.Error);
            })
            .WithName("CreateEvidenceUploadUrl")
            .Produces<UploadUrlResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        evidence.MapPost("/{id:guid}/confirm", async (Guid id, EvidenceService service, CancellationToken cancellationToken) =>
            {
                var result = await service.ConfirmAsync(id, cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Failed(result.Error);
            })
            .WithName("ConfirmEvidence")
            .Produces<EvidenceView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        evidence.MapDelete("/{id:guid}", async (Guid id, EvidenceService service, CancellationToken cancellationToken) =>
            {
                var result = await service.DeleteAsync(id, cancellationToken);
                return result.IsSuccess ? Results.NoContent() : Failed(result.Error);
            })
            .WithName("DeleteEvidence")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // The paths sit under /assignments because the evidence belongs to a mission of the child's assignment.
        var missions = app.MapGroup("/assignments/{assignmentId:guid}/missions/{key}")
            .WithTags("Evidence")
            .RequireAuthorization(AuthPolicies.Child);

        missions.MapGet("/evidence", async (Guid assignmentId, string key, EvidenceService service, CancellationToken cancellationToken) =>
            {
                var result = await service.ListAsync(assignmentId, key, cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Failed(result.Error);
            })
            .WithName("GetMissionEvidence")
            .Produces<MissionEvidenceView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        missions.MapPut("/reflection", async (Guid assignmentId, string key, ReflectionRequest request, ReflectionService service, CancellationToken cancellationToken) =>
            {
                var result = await service.SaveAsync(assignmentId, key, request, cancellationToken);
                return result.IsSuccess ? Results.NoContent() : Failed(result.Error);
            })
            .WithName("SaveMissionReflection")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static IResult Failed(EvidenceFailure failure) => failure.Kind switch
    {
        EvidenceFailureKind.NoChild => Results.Unauthorized(),
        EvidenceFailureKind.Validation => ValidationProblems.Create(failure.FieldErrors, failure.FieldCodes),
        EvidenceFailureKind.EvidenceNotFound => Problem(
            StatusCodes.Status404NotFound,
            "We could not find that photo or voice note.",
            EvidenceErrorCodes.EvidenceNotFound),
        EvidenceFailureKind.MissionNotFound => Problem(
            StatusCodes.Status404NotFound,
            "We could not find that mission.",
            EvidenceErrorCodes.MissionNotFound),
        EvidenceFailureKind.MissionNotOpen => Problem(
            StatusCodes.Status409Conflict,
            "You can add this when you get to this mission.",
            EvidenceErrorCodes.MissionNotOpen),
        EvidenceFailureKind.LimitReached => Problem(
            StatusCodes.Status409Conflict,
            "That is the most you can add here. Remove one first.",
            EvidenceErrorCodes.EvidenceLimit),
        EvidenceFailureKind.UploadInvalid => Problem(
            StatusCodes.Status400BadRequest,
            "That upload did not work. Please try again.",
            EvidenceErrorCodes.UploadInvalid),
        _ => Problem(
            StatusCodes.Status409Conflict,
            "Add another photo or voice note before you remove this one.",
            EvidenceErrorCodes.EvidenceRequired),
    };

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
