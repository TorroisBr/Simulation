using System.Buffers.Binary;
using System.Text;
using WorldAtlas.Desktop.Live;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class LiveHostProtocolTests
{
    [Test]
    public void StartRequestUsesDeterministicV1HeaderAndExactFramePrefix()
    {
        var frame = LiveHostProtocol.EncodeRequest(1, "start");
        var headerLength = (int)BinaryPrimitives.ReadUInt32BigEndian(frame.AsSpan(0, 4));
        var bodyLength = BinaryPrimitives.ReadUInt32BigEndian(frame.AsSpan(4, 4));
        var header = Encoding.UTF8.GetString(frame, 8, headerLength);

        Assert.That(bodyLength, Is.Zero);
        Assert.That(header, Is.EqualTo("{\"version\":1,\"id\":\"1\",\"operation\":\"start\",\"runId\":null,\"absoluteDay\":null,\"completedSequence\":null}"));
        Assert.That(frame.Length, Is.EqualTo(8 + headerLength));
    }

    [Test]
    public void AdvanceRequestUsesCanonicalRunAndBoundaryStrings()
    {
        var frame = LiveHostProtocol.EncodeRequest(2, "advance-one-day",
            "run:22222222222222222222222222222222", 1, 1);
        var headerLength = (int)BinaryPrimitives.ReadUInt32BigEndian(frame.AsSpan(0, 4));
        var header = Encoding.UTF8.GetString(frame, 8, headerLength);

        Assert.That(header, Is.EqualTo("{\"version\":1,\"id\":\"2\",\"operation\":\"advance-one-day\",\"runId\":\"run:22222222222222222222222222222222\",\"absoluteDay\":\"1\",\"completedSequence\":\"1\"}"));
        Assert.Throws<ArgumentException>(() => LiveHostProtocol.EncodeRequest(2, "advance-one-day", "run:bad", 1, 1));
    }

    [Test]
    public async Task ReadsFragmentedCapturedReplyWithoutChangingBodyBytes()
    {
        var body = Encoding.UTF8.GetBytes("{\"exact\":true}\n");
        var frame = LiveHostProtocol.EncodeFrame(Encoding.UTF8.GetBytes("{\"version\":1,\"id\":\"7\",\"status\":\"captured\"}"), body);
        using var stream = new FragmentedReadStream(frame, 3);

        var reply = await LiveHostProtocol.ReadReplyAsync(stream, 7);

        Assert.That(reply.Status, Is.EqualTo("captured"));
        Assert.That(reply.Body, Is.EqualTo(body));
    }

    [Test]
    public void RejectsOversizedHeaderBeforeAllocatingIt()
    {
        var prefix = new byte[8];
        BinaryPrimitives.WriteUInt32BigEndian(prefix.AsSpan(0, 4), LiveHostProtocol.MaximumHeaderBytes + 1U);
        Assert.ThrowsAsync<InvalidDataException>(async () =>
            await LiveHostProtocol.ReadReplyAsync(new MemoryStream(prefix), 1));
    }

    [Test]
    public void RejectsTruncatedFrameAndDuplicateHeaderFields()
    {
        Assert.ThrowsAsync<EndOfStreamException>(async () =>
            await LiveHostProtocol.ReadReplyAsync(new MemoryStream(new byte[] { 0, 0, 0, 1 }), 1));

        var duplicate = LiveHostProtocol.EncodeFrame(
            Encoding.UTF8.GetBytes("{\"version\":1,\"id\":\"1\",\"status\":\"captured\",\"status\":\"stopped\"}"),
            new byte[] { 1 });
        Assert.ThrowsAsync<InvalidDataException>(async () =>
            await LiveHostProtocol.ReadReplyAsync(new MemoryStream(duplicate), 1));
    }

    [Test]
    public void RejectsStaleIdsUnexpectedStatusesAndBodyOnControlReply()
    {
        var stale = Reply("2", "stopped", []);
        Assert.ThrowsAsync<InvalidDataException>(async () =>
            await LiveHostProtocol.ReadReplyAsync(new MemoryStream(stale), 1));

        var unknown = Reply("1", "recovered", []);
        Assert.ThrowsAsync<InvalidDataException>(async () =>
            await LiveHostProtocol.ReadReplyAsync(new MemoryStream(unknown), 1));

        var controlBody = Reply("1", "stopped", new byte[] { 1 });
        Assert.ThrowsAsync<InvalidDataException>(async () =>
            await LiveHostProtocol.ReadReplyAsync(new MemoryStream(controlBody), 1));
    }

    private static byte[] Reply(string id, string status, byte[] body) =>
        LiveHostProtocol.EncodeFrame(Encoding.UTF8.GetBytes($"{{\"version\":1,\"id\":\"{id}\",\"status\":\"{status}\"}}"), body);

    private sealed class FragmentedReadStream(byte[] bytes, int fragmentSize) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            base.ReadAsync(buffer[..Math.Min(buffer.Length, fragmentSize)], cancellationToken);
    }
}
