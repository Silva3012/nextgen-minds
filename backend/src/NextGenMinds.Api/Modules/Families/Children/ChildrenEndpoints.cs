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
                    _ => Results.ValidationProblem(
                        result.Error.FieldErrors.ToDictionary(pair => pair.Key, pair => pair.Value)),
                };
            })
            .WithName("AddChild")
            .Produces<ChildSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static IResult Problem(int statusCode, string title, string code) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
