using Microsoft.AspNetCore.Diagnostics;

namespace NextGenMinds.Api.Shared.Tenancy;

/// <summary>
/// Turns <see cref="FamilyNoLongerExistsException"/> into 401 <c>family_gone</c>: a copied cookie from before the family was deleted
/// is no longer a valid sign-in, the same answer it gets once the 1-minute recheck (D-032) catches up. Other exceptions are left alone.
/// </summary>
public sealed class FamilyNoLongerExistsHandler : IExceptionHandler
{
    public const string Code = "family_gone";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not FamilyNoLongerExistsException)
        {
            return false;
        }

        await Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "This account is not here any more. Please sign in again.",
                extensions: new Dictionary<string, object?> { ["code"] = Code })
            .ExecuteAsync(httpContext);
        return true;
    }
}
