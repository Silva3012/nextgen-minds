using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>Holds a <see cref="PdfRenderGate"/> slot for the length of a PDF endpoint. Runs after authorisation, so only signed-in people can queue.</summary>
public sealed class PdfRenderFilter(PdfRenderGate gate) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        using var lease = await gate.AcquireAsync(context.HttpContext.RequestAborted);
        return lease.IsAcquired ? await next(context) : TooManyRequests.Create(PdfRenderGate.RetryAfterSeconds);
    }
}
