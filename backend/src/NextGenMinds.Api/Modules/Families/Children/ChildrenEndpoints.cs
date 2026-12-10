using NextGenMinds.Api.Shared.Http;

namespace NextGenMinds.Api.Modules.Families.Children;

public static class ChildrenEndpoints
{
    public static IEndpointRouteBuilder MapChildrenEndpoints(this IEndpointRouteBuilder app)
    {
        var children = app.MapGroup("/children")
            .WithTags("Children")
            .RequireAuthorization(AuthPolicies.Adult);

        children.MapGet("/", async (ChildrenService service, CancellationToken cancellationToken) =>
                Results.Ok(await service.ListChildrenAsync(cancellationToken)))
            .WithName("ListChildren")
            .Produces<IReadOnlyList<ChildSummary>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        children.MapPost("/", async (AddChildRequest request, ChildrenService service, CancellationToken cancellationToken) =>
            {
                var result = await service.AddChildAsync(request, cancellationToken);
                if (result.IsSuccess)
                {
                    return Results.Json(result.Value, statusCode: StatusCodes.Status201Created);
                }

                return result.Error.Kind switch
                {
                    ChildFailureKind.NameTaken => Problem(
                        StatusCodes.Status409Conflict,
                        "You already have a child with that name.",
                        ChildErrorCodes.NameTaken),
                    ChildFailureKind.LimitReached => Problem(
                        StatusCodes.Status409Conflict,
                        $"You can add up to {ChildrenService.MaxChildrenPerFamily} children.",
                        ChildErrorCodes.LimitReached),
                    ChildFailureKind.NoFamily => Results.Unauthorized(),
                    _ => ValidationProblems.Create(result.Error.FieldErrors, result.Error.FieldCodes),
                };
            })
            .WithName("AddChild")
            .Produces<ChildSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        children.MapPut("/{id:guid}/pin", async (Guid id, SetChildPinRequest request, ChildrenService service, CancellationToken cancellationToken) =>
            {
                var result = await service.SetPinAsync(id, request, cancellationToken);
                if (result.IsSuccess)
                {
                    return Results.NoContent();
                }

                return result.Error.Kind switch
                {
                    ChildFailureKind.NotFound => Problem(
                        StatusCodes.Status404NotFound,
                        "We could not find that child.",
                        ChildErrorCodes.ChildNotFound),
                    ChildFailureKind.NoFamily => Results.Unauthorized(),
                    _ => ValidationProblems.Create(result.Error.FieldErrors, result.Error.FieldCodes),
                };
            })
            .WithName("SetChildPin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
