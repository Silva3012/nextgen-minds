using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using NextGenMinds.IntegrationTests.Families;
using NextGenMinds.IntegrationTests.Quests;

namespace NextGenMinds.IntegrationTests.Portfolio;

/// <summary>What the browser does: ask the API for an upload link, PUT the file straight to storage, tell the API it is there.</summary>
internal sealed class EvidenceClient(QuestRequestApiFixture fixture)
{
    // Not the API's client: the file goes to the storage emulator.
    private static readonly HttpClient _storage = new();

    /// <summary>A file that starts like a JPEG (the API checks the first bytes on confirm) and is padded to <paramref name="length"/>.</summary>
    public static byte[] Bytes(int length, byte fill = 7) => WithStart([0xFF, 0xD8, 0xFF], length, fill);

    /// <summary>A file that starts like the audio type (webm, ogg or mp4; parameters such as codecs are ignored) and is padded to <paramref name="length"/>.</summary>
    public static byte[] AudioBytes(string contentType, int length, byte fill = 7) =>
        contentType.Split(';')[0].Trim().ToLowerInvariant() switch
        {
            "audio/webm" => WithStart([0x1A, 0x45, 0xDF, 0xA3], length, fill),
            "audio/ogg" => WithStart("OggS"u8.ToArray(), length, fill),
            "audio/mp4" => WithStart([0, 0, 0, 0x20, .. "ftypM4A "u8.ToArray()], length, fill),
            _ => Bytes(length, fill),
        };

    /// <summary>What a well-behaved browser would send for this type.</summary>
    public static byte[] ValidBytes(string contentType, int length = 1500) =>
        contentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ? AudioBytes(contentType, length) : Bytes(length);

    private static byte[] WithStart(byte[] start, int length, byte fill)
    {
        var bytes = new byte[Math.Max(length, start.Length)];
        Array.Fill(bytes, fill);
        start.CopyTo(bytes, 0);
        return bytes;
    }

    public Task<HttpResponseMessage> RequestUploadAsync(
        CookieClient client,
        Guid assignmentId,
        string missionKey,
        string kind = "Photo",
        string contentType = "image/jpeg",
        long sizeBytes = 1000)
    {
        // The frozen test clock signs the link; storage checks it against real time.
        fixture.Clock.CatchUpWithSystemClock();
        return client.PostAsync("/evidence/upload-url", new { assignmentId, missionKey, kind, contentType, sizeBytes });
    }

    /// <summary>PUTs the bytes to the link with the headers the API listed (or the given content type instead).</summary>
    public static async Task<HttpResponseMessage> PutAsync(JsonElement upload, byte[] bytes, string? contentType = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, upload.GetProperty("uploadUrl").GetString());
        request.Content = new ByteArrayContent(bytes);
        foreach (var header in upload.GetProperty("headers").EnumerateObject())
        {
            if (header.Name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
            {
                request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType ?? header.Value.GetString()!);
            }
            else
            {
                request.Headers.Add(header.Name, header.Value.GetString());
            }
        }

        return await _storage.SendAsync(request);
    }

    public static Task<HttpResponseMessage> ConfirmAsync(CookieClient client, Guid evidenceId) =>
        client.PostAsync($"/evidence/{evidenceId}/confirm");

    /// <summary>The whole happy path for one file. Returns the evidence id; fails the test if any step does.</summary>
    public async Task<Guid> AddAsync(
        CookieClient client,
        Guid assignmentId,
        string missionKey,
        string kind = "Photo",
        string contentType = "image/jpeg",
        byte[]? bytes = null)
    {
        bytes ??= ValidBytes(contentType);
        var requested = await RequestUploadAsync(client, assignmentId, missionKey, kind, contentType, bytes.Length);
        Assert.Equal(HttpStatusCode.Created, requested.StatusCode);
        var upload = await CookieClient.ReadAsync(requested);
        Assert.Equal(HttpStatusCode.Created, (await PutAsync(upload, bytes)).StatusCode);
        var evidenceId = upload.GetProperty("evidenceId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await ConfirmAsync(client, evidenceId)).StatusCode);
        return evidenceId;
    }

    /// <summary>Adds a photo when the mission has no evidence yet. Never fails: for tests that only need Finish to be allowed.</summary>
    public async Task EnsureEvidenceAsync(CookieClient client, Guid assignmentId, string missionKey)
    {
        var listed = await client.GetAsync($"/assignments/{assignmentId}/missions/{missionKey}/evidence");
        if (listed.StatusCode != HttpStatusCode.OK
            || (await CookieClient.ReadAsync(listed)).GetProperty("items").GetArrayLength() > 0)
        {
            return;
        }

        var requested = await RequestUploadAsync(client, assignmentId, missionKey);
        if (requested.StatusCode != HttpStatusCode.Created)
        {
            return; // a locked mission, for example: the test is about that
        }

        var upload = await CookieClient.ReadAsync(requested);
        await PutAsync(upload, Bytes(1500));
        await ConfirmAsync(client, upload.GetProperty("evidenceId").GetGuid());
    }
}
