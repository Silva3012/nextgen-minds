namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// The first bytes of a file say what it really is. The browser announces a type when it uploads, but storage keeps whatever
/// it was sent, so on confirm the API reads the start of the blob and refuses a file whose bytes do not match its type (D-030).
/// This is a cheap check that the file is the kind of file we said we store, not a virus scan and not a full decode.
/// </summary>
public static class EvidenceSignatures
{
    /// <summary>How many bytes from the start of a file are enough for every check below (the longest is MP4's, 8).</summary>
    public const int HeadBytes = 16;

    private static ReadOnlySpan<byte> Jpeg => [0xFF, 0xD8, 0xFF];

    private static ReadOnlySpan<byte> Ebml => [0x1A, 0x45, 0xDF, 0xA3]; // WebM (Matroska)

    private static ReadOnlySpan<byte> Ogg => "OggS"u8;

    private static ReadOnlySpan<byte> Ftyp => "ftyp"u8; // MP4 and M4A, at offset 4 (after the 4-byte box size)

    /// <summary>
    /// True when <paramref name="head"/> (the first bytes of the file) fit <paramref name="contentType"/>, a normalised type from
    /// <see cref="EvidenceRules.NormaliseContentType"/>. Only the types <see cref="EvidenceRules"/> allows have a signature;
    /// any other type never matches.
    /// </summary>
    public static bool Matches(string contentType, ReadOnlySpan<byte> head) => contentType switch
    {
        EvidenceRules.PhotoContentType => head.StartsWith(Jpeg),
        "audio/webm" => head.StartsWith(Ebml),
        "audio/ogg" => head.StartsWith(Ogg),
        "audio/mp4" => head.Length >= 8 && head[4..8].SequenceEqual(Ftyp),
        _ => false,
    };
}
