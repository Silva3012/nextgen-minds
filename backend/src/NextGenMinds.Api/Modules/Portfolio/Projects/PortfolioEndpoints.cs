using NextGenMinds.Api.Modules.Families;
using NextGenMinds.Api.Modules.Portfolio.Pdf;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.Api.Modules.Portfolio.Projects;

/// <summary>
/// "My projects" and the portfolio PDF. The child reads their own page and PDF under the Child policy; a parent downloads one
/// of their children's PDFs under the Adult policy (which refuses a child session and kid mode with a 403).
/// </summary>
public static class PortfolioEndpoints
{
    private const string _pdf = "application/pdf";

    public static IEndpointRouteBuilder MapPortfolioEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/me/portfolio", async (PortfolioService service, CancellationToken cancellationToken) =>
            {
                var result = await service.GetForCurrentChildAsync(cancellationToken);
                return result.IsSuccess ? Results.Ok(result.Value) : Results.Unauthorized();
            })
            .WithTags("Portfolio")
            .RequireAuthorization(AuthPolicies.Child)
            .WithName("GetMyPortfolio")
            .Produces<PortfolioView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapGet("/me/portfolio.pdf", async (PortfolioPdfService service, HttpContext http, CancellationToken cancellationToken) =>
            {
                var result = await service.GetForCurrentChildAsync(cancellationToken);
                return result.IsSuccess ? Download(http, result.Value) : Results.Unauthorized();
            })
            .WithTags("Portfolio")
            .RequireAuthorization(AuthPolicies.Child)
            .RequireRateLimiting(RateLimitPolicies.PdfDownloads)
            .AddEndpointFilter<PdfRenderFilter>()
            .WithName("GetMyPortfolioPdf")
            .Produces<byte[]>(StatusCodes.Status200OK, _pdf)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        app.MapGet("/parent/children/{childId:guid}/portfolio.pdf", async (Guid childId, PortfolioPdfService service, HttpContext http, CancellationToken cancellationToken) =>
            {
                var result = await service.GetForChildAsync(childId, cancellationToken);
                return result.IsSuccess
                    ? Download(http, result.Value)
                    : Results.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "We could not find that child.",
                        extensions: new Dictionary<string, object?> { ["code"] = ProgressEndpoints.ChildNotFoundCode });
            })
            .WithTags("Portfolio")
            .RequireAuthorization(AuthPolicies.Adult)
            .RequireRateLimiting(RateLimitPolicies.PdfDownloads)
            .AddEndpointFilter<PdfRenderFilter>()
            .WithName("GetChildPortfolioPdf")
            .Produces<byte[]>(StatusCodes.Status200OK, _pdf)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return app;
    }

    /// <summary>An attachment that is never cached: it holds a child's work and is made fresh each time.</summary>
    private static IResult Download(HttpContext http, PortfolioFile file)
    {
        http.Response.Headers.CacheControl = "no-store";
        return Results.File(file.Content, _pdf, file.FileName);
    }
}
