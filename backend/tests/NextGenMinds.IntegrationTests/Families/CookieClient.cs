using System.Net.Http.Json;
using System.Text.Json;

namespace NextGenMinds.IntegrationTests.Families;

/// <summary>An HttpClient with a hand-rolled cookie jar, so a test can drop one cookie (for example the adult one).</summary>
internal sealed class CookieClient(HttpClient inner) : IDisposable
{
    private readonly Dictionary<string, string> _cookies = [];

    public IReadOnlyDictionary<string, string> Cookies => _cookies;

    /// <summary>Headers sent with every request, for example <c>X-Forwarded-For</c>.</summary>
    public Dictionary<string, string> Headers { get; } = [];

    public Task<HttpResponseMessage> GetAsync(string url) => SendAsync(HttpMethod.Get, url, null);

    public Task<HttpResponseMessage> DeleteAsync(string url) => SendAsync(HttpMethod.Delete, url, null);

    public Task<HttpResponseMessage> PostAsync(string url, object? body = null) => SendAsync(HttpMethod.Post, url, body);

    public Task<HttpResponseMessage> PutAsync(string url, object? body = null) => SendAsync(HttpMethod.Put, url, body);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        foreach (var (name, value) in Headers)
        {
            request.Headers.Add(name, value);
        }

        if (_cookies.Count > 0)
        {
            request.Headers.Add("Cookie", string.Join("; ", _cookies.Select(pair => $"{pair.Key}={pair.Value}")));
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await inner.SendAsync(request, CancellationToken.None);
        if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var header in setCookies)
            {
                Remember(header);
            }
        }

        return response;
    }

    public void Set(string cookieName, string value) => _cookies[cookieName] = value;

    public void Drop(string cookieName) => _cookies.Remove(cookieName);

    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);

    public void Dispose() => inner.Dispose();

    private void Remember(string setCookieHeader)
    {
        var parts = setCookieHeader.Split(';', StringSplitOptions.TrimEntries);
        var pair = parts[0].Split('=', 2);
        var expired = parts.Any(p => p.StartsWith("expires=", StringComparison.OrdinalIgnoreCase)
            && DateTimeOffset.TryParse(p["expires=".Length..], out var at)
            && at < DateTimeOffset.UtcNow);
        if (pair[1].Length == 0 || expired)
        {
            _cookies.Remove(pair[0]);
        }
        else
        {
            _cookies[pair[0]] = pair[1];
        }
    }
}
