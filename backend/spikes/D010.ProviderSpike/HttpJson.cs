using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace D010.ProviderSpike;

/// <summary>POST JSON with a small retry on 429/5xx. Latency is the last attempt only, so backoff waits do not count.</summary>
internal static class HttpJson
{
    public static async Task<(JsonNode? Body, string? Error, TimeSpan Latency)> PostAsync(
        HttpClient http,
        Uri url,
        IReadOnlyDictionary<string, string> headers,
        JsonObject body,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var watch = Stopwatch.StartNew();
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
            };
            foreach (var (name, value) in headers)
            {
                request.Headers.TryAddWithoutValidation(name, value);
            }

            HttpResponseMessage response;
            string text;
            try
            {
                response = await http.SendAsync(request, cancellationToken);
                text = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // HttpClient.Timeout elapsed. Try once more, then record it as a failed call instead of crashing the run.
                if (attempt < 2)
                {
                    continue;
                }

                return (null, $"timeout after {http.Timeout.TotalSeconds:0} s", watch.Elapsed);
            }
            catch (HttpRequestException ex)
            {
                if (attempt < 2)
                {
                    continue;
                }

                return (null, $"network error: {ex.Message}", watch.Elapsed);
            }

            using var _ = response;
            var retryable = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
            if (retryable && attempt < 4)
            {
                await Task.Delay(TimeSpan.FromSeconds(5 * attempt), cancellationToken);
                continue;
            }

            watch.Stop();
            return response.IsSuccessStatusCode
                ? (JsonNode.Parse(text), null, watch.Elapsed)
                : (null, $"HTTP {(int)response.StatusCode}: {Truncate(text)}", watch.Elapsed);
        }
    }

    private static string Truncate(string text) => text.Length <= 400 ? text : text[..400];
}
