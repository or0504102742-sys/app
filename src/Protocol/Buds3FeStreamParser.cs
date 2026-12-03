namespace GalaxyBudsStudio.Protocol;

public sealed record BudsBatteryStatus(int? Left, int? Right, int? Case, byte MessageId);

/// <summary>
/// Independently implemented Buds3 FE frame parser. Field offsets follow the
/// hardware-verified protocol notes documented in docs/Buds3FE-Protocol.md.
/// Frame: FD | length(LE, low 10 bits) | message id | payload | CRC16/XMODEM(LE) | DD.
/// </summary>
public sealed class Buds3FeStreamParser
{
    private readonly List<byte> _buffer = [];

    public void Reset() => _buffer.Clear();

    public IReadOnlyList<BudsBatteryStatus> Feed(ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes) _buffer.Add(value);
        var results = new List<BudsBatteryStatus>();

        while (true)
        {
            while (_buffer.Count > 0 && _buffer[0] != 0xFD) _buffer.RemoveAt(0);
            if (_buffer.Count < 4) break;

            var length = (_buffer[1] | (_buffer[2] << 8)) & 0x03FF;
            if (length < 3 || length > 1024)
            {
                _buffer.RemoveAt(0);
                continue;
            }

            var frameSize = length + 4;
            if (_buffer.Count < frameSize) break;
            if (_buffer[frameSize - 1] != 0xDD)
            {
                _buffer.RemoveAt(0);
                continue;
            }

            var payloadLength = length - 3;
            var messageId = _buffer[3];
            var crcOffset = 4 + payloadLength;
            var expectedCrc = (ushort)(_buffer[crcOffset] | (_buffer[crcOffset + 1] << 8));
            var crcInput = _buffer.GetRange(3, 1 + payloadLength).ToArray();
            _buffer.RemoveRange(0, frameSize);

            if (Crc16Xmodem(crcInput) != expectedCrc) continue;

            int? left = null, right = null, @case = null;
            // 0x61: p[2]=left, p[3]=right, p[7]=case (verified Buds3 FE offsets).
            if (messageId == 0x61 && payloadLength > 7)
            {
                left = ValidBattery(crcInput[3]);
                right = ValidBattery(crcInput[4]);
                @case = ValidBattery(crcInput[8]);
            }
            // 0x60: p[1]=left, p[2]=right, p[6]=case (verified Buds3 FE offsets).
            else if (messageId == 0x60 && payloadLength > 6)
            {
                left = ValidBattery(crcInput[2]);
                right = ValidBattery(crcInput[3]);
                @case = ValidBattery(crcInput[7]);
            }

            if (messageId is 0x60 or 0x61)
                results.Add(new BudsBatteryStatus(left, right, @case, messageId));
        }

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
