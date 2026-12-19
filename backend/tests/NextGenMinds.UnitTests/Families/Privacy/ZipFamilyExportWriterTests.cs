using System.IO.Compression;
using System.Text;
using System.Text.Json;
using NextGenMinds.Api.Modules.Families.Privacy;

namespace NextGenMinds.UnitTests.Families.Privacy;

public sealed class ZipFamilyExportWriterTests
{
    /// <summary>A stream like an HTTP response body: it can be written to but not read, sought or measured.</summary>
    private sealed class ForwardOnlyStream(Stream inner) : Stream
    {
        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() => inner.Flush();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            inner.WriteAsync(buffer, offset, count, cancellationToken);

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            inner.WriteAsync(buffer, cancellationToken);
    }

    [Fact]
    public async Task Write_FilesThenFamilyJson_ProducesAZipWithBothOnAForwardOnlyStream()
    {
        var memory = new MemoryStream();
        var photo = new byte[] { 0xFF, 0xD8, 0xFF, 1, 2, 3 };
        await using (var writer = await ZipFamilyExportWriter.CreateAsync(new ForwardOnlyStream(memory), CancellationToken.None))
        {
            await writer.AddFileAsync("evidence/sipho/juice-lab/mix-1.jpg", new MemoryStream(photo), CancellationToken.None);
            writer.ReportMissingFile("evidence/sipho/juice-lab/mix-2.jpg");
            await writer.WriteFamilyJsonAsync(DateTimeOffset.UnixEpoch, CancellationToken.None);

            Assert.Equal(1, writer.FileCount);
            Assert.Equal(1, writer.MissingFileCount);
        }

        memory.Position = 0;
        using var zip = new ZipArchive(memory, ZipArchiveMode.Read);
        Assert.Equal(["evidence/sipho/juice-lab/mix-1.jpg", "family.json"], zip.Entries.Select(e => e.FullName));
        using var fileStream = zip.GetEntry("evidence/sipho/juice-lab/mix-1.jpg")!.Open();
        using var copy = new MemoryStream();
        await fileStream.CopyToAsync(copy);
        Assert.Equal(photo, copy.ToArray());
        using var json = new StreamReader(zip.GetEntry("family.json")!.Open(), Encoding.UTF8);
        var root = JsonDocument.Parse(await json.ReadToEndAsync()).RootElement;
        Assert.Equal("evidence/sipho/juice-lab/mix-2.jpg", root.GetProperty("missingFiles")[0].GetString());
    }
}
