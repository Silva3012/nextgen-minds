using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>
/// At most a few portfolio PDFs are rendered at once in this API process (D-030): rendering is CPU- and memory-heavy, so a
/// burst of downloads must not starve everything else. A few more wait their turn; beyond that the answer is a 429.
/// A <see cref="ConcurrencyLimiter"/> from the framework's rate limiting, one for the whole process.
/// </summary>
public sealed class PdfRenderGate : IDisposable
{
    /// <summary>What <c>Retry-After</c> says when no slot is free. A render takes a few seconds.</summary>
    public const int RetryAfterSeconds = 5;

    private readonly ConcurrencyLimiter _limiter;

    public PdfRenderGate(IOptions<RateLimitOptions> options)
    {
        var limits = options.Value;
        _limiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions
        {
            // "Disabled" means no limit, not zero slots.
            PermitLimit = limits.Enabled ? limits.MaxConcurrentPdfRenders : int.MaxValue / 2,
            QueueLimit = limits.PdfRenderQueueLimit,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        });
    }

    /// <summary>A lease for one render slot. <c>IsAcquired</c> is false when every slot and every place in the queue is taken. Dispose it to free the slot.</summary>
    public ValueTask<RateLimitLease> AcquireAsync(CancellationToken cancellationToken) => _limiter.AcquireAsync(1, cancellationToken);

    public void Dispose() => _limiter.Dispose();
}
