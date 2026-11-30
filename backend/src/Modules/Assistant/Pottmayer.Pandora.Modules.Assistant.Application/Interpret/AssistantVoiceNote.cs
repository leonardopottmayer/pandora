using System.Buffers.Binary;
using Concentus;
using Concentus.Enums;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Interpret;

/// <summary>A spoken reply as a Telegram voice note: an OGG/Opus file and how long it plays.</summary>
public sealed record VoiceNote(byte[] Ogg, TimeSpan Duration);

/// <summary>
/// Turns the speech provider's WAV (16-bit PCM) into an OGG/Opus voice note, the format Telegram shows as
/// a voice message. Opus at 32 kbps makes a note about a tenth of the WAV, small enough to ride the outbox.
/// The OGG pages are written here (RFC 7845): Concentus.Oggfile ended the stream with an empty packet that
/// ffmpeg, and so Telegram Desktop, refuses to read.
/// </summary>
public static class AssistantVoiceNote
{
    private const int Bitrate = 32_000;
    private const int OpusRate = 48_000;

    public static VoiceNote Encode(byte[] wav)
    {
        var (sampleRate, channels, pcm) = ReadWav(wav);
        var samples = new short[pcm.Length / 2];
        for (var i = 0; i < samples.Length; i++)
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i * 2));

        var encoder = OpusCodecFactory.CreateEncoder(sampleRate, channels, OpusApplication.OPUS_APPLICATION_VOIP);
        encoder.Bitrate = Bitrate;
        var frame = sampleRate / 50 * channels;                        // 20 ms
        var scale = OpusRate / sampleRate;                             // granule positions count 48 kHz samples
        var preSkip = encoder.Lookahead * scale;

        var ogg = new OggWriter();
        ogg.Page([OpusHead(channels, preSkip, sampleRate)], granule: 0, first: true);
        ogg.Page([OpusTags()], granule: 0);

        var packets = new List<byte[]>();
        var segments = 0;
        var buffer = new byte[4000];
        var input = new short[frame];
        long encoded = 0;
        for (var offset = 0; offset < samples.Length; offset += frame)
        {
            Array.Clear(input);                                        // the last frame is padded with silence
            var count = Math.Min(frame, samples.Length - offset);
            Array.Copy(samples, offset, input, 0, count);
            var length = encoder.Encode(input, frame / channels, buffer, buffer.Length);

            if (segments + length / 255 + 1 > 255)                     // a page holds at most 255 segments
            {
                ogg.Page(packets, preSkip + encoded * scale);
                packets.Clear();
                segments = 0;
            }
            packets.Add(buffer[..length]);
            segments += length / 255 + 1;
            encoded += count / channels;

            var last = offset + frame >= samples.Length;
            if (packets.Count == 50 || last)                           // a page a second
            {
                ogg.Page(packets, preSkip + encoded * scale, last: last);
                packets.Clear();
                segments = 0;
            }
        }

        return new VoiceNote(ogg.ToArray(), TimeSpan.FromSeconds((double)samples.Length / channels / sampleRate));
    }

    private static byte[] OpusHead(int channels, int preSkip, int sampleRate)
    {
        var head = new byte[19];
        "OpusHead"u8.CopyTo(head);
        head[8] = 1;                                                   // version
        head[9] = (byte)channels;
        BinaryPrimitives.WriteUInt16LittleEndian(head.AsSpan(10), (ushort)preSkip);
        BinaryPrimitives.WriteUInt32LittleEndian(head.AsSpan(12), (uint)sampleRate);
        return head;                                                   // gain 0, mapping family 0
    }

    private static byte[] OpusTags()
    {
        var vendor = "pandora"u8;
        var tags = new byte[8 + 4 + vendor.Length + 4];
        "OpusTags"u8.CopyTo(tags);
        BinaryPrimitives.WriteUInt32LittleEndian(tags.AsSpan(8), (uint)vendor.Length);
        vendor.CopyTo(tags.AsSpan(12));
        return tags;                                                   // no comments
    }

    /// <summary>The format and samples of a PCM WAV, walking its chunks (others, like C2PA, are skipped).</summary>
    private static (int SampleRate, int Channels, byte[] Pcm) ReadWav(byte[] wav)
    {
        var span = wav.AsSpan();
        if (span.Length < 12 || !span[..4].SequenceEqual("RIFF"u8) || !span[8..12].SequenceEqual("WAVE"u8))
            throw new FormatException("Not a WAV file.");

        int? sampleRate = null, channels = null;
        for (var i = 12; i + 8 <= span.Length;)
        {
            var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(span[(i + 4)..]);
            var body = span.Slice(i + 8, Math.Min(size, span.Length - i - 8));
            if (span.Slice(i, 4).SequenceEqual("fmt "u8))
            {
                if (BinaryPrimitives.ReadInt16LittleEndian(body) != 1 || BinaryPrimitives.ReadInt16LittleEndian(body[14..]) != 16)
                    throw new FormatException("Only 16-bit PCM WAV is supported.");
                channels = BinaryPrimitives.ReadInt16LittleEndian(body[2..]);
                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(body[4..]);
            }
            else if (span.Slice(i, 4).SequenceEqual("data"u8) && sampleRate is { } rate && channels is { } count)
            {
                if (OpusRate % rate != 0 || rate < 8000)
                    throw new FormatException($"Opus cannot take {rate} Hz.");
                return (rate, count, body.ToArray());
            }
            i += 8 + size + (size & 1);
        }

        throw new FormatException("The WAV has no format or no samples.");
    }

    /// <summary>OGG pages for one logical stream: lacing, page flags and the page CRC.</summary>
    private sealed class OggWriter
    {
        private static readonly uint[] CrcTable = BuildCrcTable();
        private readonly MemoryStream _output = new();
        private readonly uint _serial = (uint)Random.Shared.Next();
        private uint _sequence;

        public void Page(IReadOnlyList<byte[]> packets, long granule, bool first = false, bool last = false)
        {
            var segments = new List<byte>();
            foreach (var packet in packets)
            {
                for (var left = packet.Length; ; left -= 255)
                {
                    segments.Add((byte)Math.Min(left, 255));
                    if (left < 255)
                        break;
                }
            }

            var header = new byte[27 + segments.Count];
            "OggS"u8.CopyTo(header);
            header[5] = (byte)((first ? 2 : 0) | (last ? 4 : 0));
            BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(6), granule);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(14), _serial);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(18), _sequence++);
            header[26] = (byte)segments.Count;
            segments.CopyTo(header, 27);

            var crc = Crc(0, header);
            foreach (var packet in packets)
                crc = Crc(crc, packet);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(22), crc);

            _output.Write(header);
            foreach (var packet in packets)
                _output.Write(packet);
        }

        public byte[] ToArray() => _output.ToArray();

        private static uint Crc(uint crc, ReadOnlySpan<byte> data)
        {
            foreach (var b in data)
                crc = (crc << 8) ^ CrcTable[((crc >> 24) ^ b) & 0xff];
            return crc;
        }

        private static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                var r = i << 24;
                for (var bit = 0; bit < 8; bit++)
                    r = (r & 0x80000000) != 0 ? (r << 1) ^ 0x04C11DB7 : r << 1;
                table[i] = r;
            }
            return table;
        }
    }
}
