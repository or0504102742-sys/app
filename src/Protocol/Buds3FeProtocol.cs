using System.Buffers.Binary;

namespace GalaxyBudsStudio.Protocol;

/// <summary>
/// Minimal SPP framing and command definitions for Galaxy Buds3 FE.
/// This is an independent implementation; it does not bundle another client.
/// </summary>
public static class Buds3FeProtocol
{
    public static readonly Guid ServiceUuid = new("2e73a4ad-332d-41fc-90e2-16bef06523f2");

    private const byte StartByte = 0xFD;
    private const byte EndByte = 0xDD;

    // SPP command identifiers used by this application.
    private const byte NoiseControls = 0x79; // Candidate opcode from Buds3 FE reverse-engineering; hardware confirmation still required.
    private const byte Equalizer = 134;
    private const byte CustomEqualizer = 137;
    private const byte LockTouchpad = 144;

    public static byte[] SetNoiseMode(int mode)
    {
        if (mode is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(mode));
        return BuildFrame(NoiseControls, [(byte)mode]);
    }

    public static byte[][] SetCustomEqualizer(IReadOnlyList<int> bands)
    {
        if (bands.Count != 9) throw new ArgumentException("נדרשים 9 ערוצי EQ.", nameof(bands));
        var payload = new byte[10];
        payload[0] = 9;
        for (var i = 0; i < 9; i++)
        {
            if (bands[i] is < -10 or > 10) throw new ArgumentOutOfRangeException(nameof(bands));
            payload[i + 1] = unchecked((byte)(sbyte)bands[i]);
        }

        // Custom curve + Samsung custom-preset slot (index 6, transmitted as 7).
        return
        [
            BuildFrame(CustomEqualizer, payload),
            BuildFrame(Equalizer, [7])
        ];
    }

    public static byte[] SetTouchControlsLocked(bool locked)
    {
        // Buds3-family payload: master switch followed by tap/double/triple/hold flags.
        return BuildFrame(LockTouchpad, [(byte)(locked ? 0 : 1), 1, 1, 1, 1]);
    }

    public static byte[] BuildFrame(byte messageId, ReadOnlySpan<byte> payload)
    {
        var size = checked((ushort)(1 + payload.Length + 2)); // id + payload + CRC
        var frame = new byte[1 + 2 + size + 1];
        frame[0] = StartByte;
        BinaryPrimitives.WriteUInt16LittleEndian(frame.AsSpan(1, 2), size);
        frame[3] = messageId;
        payload.CopyTo(frame.AsSpan(4));
        var crc = Crc16Ccitt(frame.AsSpan(3, 1 + payload.Length));
        BinaryPrimitives.WriteUInt16LittleEndian(frame.AsSpan(frame.Length - 3, 2), crc);
        frame[^1] = EndByte;
        return frame;
    }

    private static ushort Crc16Ccitt(ReadOnlySpan<byte> data)
    {
        ushort crc = 0;
        foreach (var value in data)
        {
            crc ^= (ushort)(value << 8);
            for (var bit = 0; bit < 8; bit++)
                crc = (ushort)((crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1);
        }
        return crc;
    }
}
