using System.Buffers.Binary;
using Pottmayer.Pandora.Modules.Assistant.Application.Interpret;
using Xunit;

namespace Pottmayer.Pandora.Modules.Assistant.Tests;

public sealed class AssistantVoiceNoteTests
{
    /// <summary>A 24 kHz mono 16-bit WAV of a tone, with a trailing chunk like the C2PA one Gemini adds.</summary>
    private static byte[] Wav(double seconds)
    {
        var samples = (int)(24000 * seconds);
        var data = new byte[samples * 2];
        for (var i = 0; i < samples; i++)
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i * 2), (short)(8000 * Math.Sin(2 * Math.PI * 440 * i / 24000)));
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + data.Length + 12); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(24000); w.Write(48000); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(data.Length); w.Write(data);
        w.Write("C2PA"u8); w.Write(4); w.Write("junk"u8);
        return ms.ToArray();
    }

    [Fact]
    public void A_wav_becomes_a_much_smaller_ogg_opus_note_of_the_same_length()
    {
        var wav = Wav(2);

        var note = AssistantVoiceNote.Encode(wav);

        Assert.Equal("OggS", System.Text.Encoding.ASCII.GetString(note.Ogg, 0, 4));
        Assert.Contains("OpusHead", System.Text.Encoding.ASCII.GetString(note.Ogg));
        Assert.Equal(TimeSpan.FromSeconds(2), note.Duration);
        Assert.True(note.Ogg.Length < wav.Length / 5, $"{note.Ogg.Length} bytes");

        // Pages: the last one ends the stream, none carries an empty packet (ffmpeg refuses one), and the
        // final granule is the length in 48 kHz samples plus the pre-skip.
        var pages = new List<(byte Flags, long Granule, byte[] Lacing)>();
        for (var i = 0; i < note.Ogg.Length;)
        {
            var count = note.Ogg[i + 26];
            var lacing = note.Ogg[(i + 27)..(i + 27 + count)];
            pages.Add((note.Ogg[i + 5], BinaryPrimitives.ReadInt64LittleEndian(note.Ogg.AsSpan(i + 6)), lacing));
            i += 27 + count + lacing.Sum(b => b);
        }
        Assert.Equal(4, pages[^1].Flags & 4);
        Assert.DoesNotContain(pages, p => p.Lacing is [0]);
        var preSkip = BinaryPrimitives.ReadUInt16LittleEndian(note.Ogg.AsSpan(27 + 1 + 10));
        Assert.Equal(2 * 48000 + preSkip, pages[^1].Granule);
    }

    [Fact]
    public void Something_that_is_not_a_wav_is_refused()
    {
        Assert.Throws<FormatException>(() => AssistantVoiceNote.Encode([1, 2, 3]));
    }
}
