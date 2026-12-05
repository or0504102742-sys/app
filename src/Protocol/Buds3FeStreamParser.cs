namespace GalaxyBudsStudio.Protocol;

public sealed record BudsBatteryStatus(int? Left, int? Right, int? Case, byte MessageId);

/// <summary>
/// Incremental parser for the hardware-verified Galaxy Buds3 FE battery frames.
/// Frame: FD | length(LE, low 10 bits) | message id | payload | CRC16/XMODEM(LE) | DD.
/// Length counts message id + payload + CRC. CRC covers message id + payload.
/// </summary>
public sealed class Buds3FeStreamParser
{
    private const byte StartByte = 0xFD;
    private const byte EndByte = 0xDD;
    private const int HeaderSize = 3;
    private const int TrailerSize = 3; // CRC16 + end marker
    private const int MaxFrameSize = 1027; // 3-byte header + max 1021-byte body + 3-byte trailer

    private readonly List<byte> _buffer = [];

    public void Reset() => _buffer.Clear();

    public IReadOnlyList<BudsBatteryStatus> Feed(ReadOnlySpan<byte> bytes)
    {
        // Keep the parser bounded even if a peer sends an endless stream without a valid frame.
        if (bytes.Length > MaxFrameSize * 4)
            bytes = bytes[^ (MaxFrameSize * 4)..];

        foreach (var value in bytes)
            _buffer.Add(value);

        var results = new List<BudsBatteryStatus>();

        while (true)
        {
            while (_buffer.Count > 0 && _buffer[0] != StartByte)
                _buffer.RemoveAt(0);

            if (_buffer.Count < HeaderSize)
                break;

            var length = (_buffer[1] | (_buffer[2] << 8)) & 0x03FF;
            if (length < 3)
            {
                _buffer.RemoveAt(0);
                continue;
            }

            var frameSize = length + 4;
            if (_buffer.Count < frameSize)
                break;

            if (_buffer[frameSize - 1] != EndByte)
            {
                _buffer.RemoveAt(0);
                continue;
            }

            var messageId = _buffer[3];
            var payloadLength = length - 3;
            var crcOffset = 4 + payloadLength;
            var expectedCrc = (ushort)(_buffer[crcOffset] | (_buffer[crcOffset + 1] << 8));
            var crcInput = _buffer.GetRange(3, 1 + payloadLength).ToArray();

            if (Crc16Xmodem(crcInput) != expectedCrc)
            {
                // Discard only the start byte so a valid frame nested after noise can be found.
                _buffer.RemoveAt(0);
                continue;
            }

            _buffer.RemoveRange(0, frameSize);

            int? left = null;
            int? right = null;
            int? @case = null;

            // Offsets are relative to payload; crcInput[0] is the message ID.
            // 0x60 STATUS_UPDATED: p[1]=left, p[2]=right, p[6]=case.
            if (messageId == 0x60 && payloadLength >= 7)
            {
                left = ValidBattery(crcInput[2]);
                right = ValidBattery(crcInput[3]);
                @case = ValidBattery(crcInput[7]);
            }
            // 0x61 EXTENDED_STATUS_UPDATED: p[2]=left, p[3]=right, p[7]=case.
            else if (messageId == 0x61 && payloadLength >= 8)
            {
                left = ValidBattery(crcInput[3]);
                right = ValidBattery(crcInput[4]);
                @case = ValidBattery(crcInput[8]);
            }

            if (messageId is 0x60 or 0x61)
                results.Add(new BudsBatteryStatus(left, right, @case, messageId));
        }

        // A partial frame may be retained between Feed calls, but never let junk grow unbounded.
        if (_buffer.Count > MaxFrameSize)
            _buffer.RemoveRange(0, _buffer.Count - MaxFrameSize);

        return results;
    }

    private static int? ValidBattery(byte value) => value is >= 1 and <= 100 ? value : null;

    private static ushort Crc16Xmodem(ReadOnlySpan<byte> data)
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
