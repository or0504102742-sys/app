using System;
using System.Collections.Generic;

namespace GalaxyBudsStudio.Protocol;

public sealed record BudsTelemetryStatus(
    int? LeftBattery,
    int? RightBattery,
    int? CaseBattery,
    int? NoiseControlMode,
    bool? LeftInEar,
    bool? RightInEar,
    byte MessageId
);

/// <summary>
/// Incremental, bounded-memory parser for the hardware-verified Buds3 FE status frames.
/// Frame: FD | length (little-endian, low 10 bits) | message ID | payload | CRC16/XMODEM (LE) | DD.
/// Length counts message ID + payload + CRC. CRC covers message ID + payload.
/// </summary>
public sealed class Buds3FeStreamParser
{
    private const byte StartByte = 0xFD;
    private const byte EndByte = 0xDD;
    private const int MaximumFrameSize = 1027;

    private byte[] _buffer;
    private int _head;
    private int _tail;
    private int _count;

    public Buds3FeStreamParser(int capacity = 4096)
    {
        if (capacity < 16)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Buffer capacity must be at least 16 bytes.");

        _buffer = new byte[Math.Max(capacity, MaximumFrameSize)];
    }

    public void Reset()
    {
        _head = 0;
        _tail = 0;
        _count = 0;
    }

    public IReadOnlyList<BudsTelemetryStatus> Feed(ReadOnlySpan<byte> bytes)
    {
        var results = new List<BudsTelemetryStatus>();

        foreach (var value in bytes)
        {
            EnsureCapacityForOneByte();
            _buffer[_tail] = value;
            _tail = (_tail + 1) % _buffer.Length;
            _count++;

            while (TryReadFrame(out var status))
            {
                if (status is not null)
                    results.Add(status);
            }
        }

        return results;
    }

    private bool TryReadFrame(out BudsTelemetryStatus? status)
    {
        status = null;

        // Discard noise before the next frame marker.
        while (_count > 0 && Peek(0) != StartByte)
            Drop(1);

        if (_count < 4)
            return false;

        var length = (Peek(1) | (Peek(2) << 8)) & 0x03FF;
        if (length < 3)
        {
            Drop(1);
            return true;
        }

        var frameSize = length + 4;
        if (frameSize > MaximumFrameSize)
        {
            Drop(1);
            return true;
        }

        if (_count < frameSize)
            return false;

        if (Peek(frameSize - 1) != EndByte)
        {
            Drop(1);
            return true;
        }

        var payloadLength = length - 3;
        var crcInput = new byte[1 + payloadLength];
        for (var i = 0; i < crcInput.Length; i++)
            crcInput[i] = Peek(3 + i);

        var crcOffset = 4 + payloadLength;
        var expectedCrc = (ushort)(Peek(crcOffset) | (Peek(crcOffset + 1) << 8));
        if (Crc16Xmodem(crcInput) != expectedCrc)
        {
            // Keep searching from the next byte; do not trust a bad frame boundary.
            Drop(1);
            return true;
        }

        var messageId = crcInput[0];
        int? left = null;
        int? right = null;
        int? caseBattery = null;

        // Offsets below are verified against Buds3 FE status-frame captures.
        // crcInput[0] is the message ID; payload starts at crcInput[1].
        if (messageId == 0x60 && payloadLength >= 7)
        {
            left = ValidBattery(crcInput[2]);       // payload[1]
            right = ValidBattery(crcInput[3]);      // payload[2]
            caseBattery = ValidBattery(crcInput[7]); // payload[6]
        }
        else if (messageId == 0x61 && payloadLength >= 8)
        {
            left = ValidBattery(crcInput[3]);        // payload[2]
            right = ValidBattery(crcInput[4]);       // payload[3]
            caseBattery = ValidBattery(crcInput[8]); // payload[7]
        }

        Drop(frameSize);

        if (messageId is 0x60 or 0x61)
        {
            // Noise mode and in-ear offsets are intentionally null until verified
            // from Buds3 FE captures; never display guessed telemetry as real.
            status = new BudsTelemetryStatus(left, right, caseBattery, null, null, null, messageId);
        }

        return true;
    }

    private byte Peek(int offset) => _buffer[(_head + offset) % _buffer.Length];

    private void Drop(int amount)
    {
        _head = (_head + amount) % _buffer.Length;
        _count -= amount;
        if (_count == 0)
            _head = _tail;
    }

    private void EnsureCapacityForOneByte()
    {
        if (_count < _buffer.Length)
            return;

        var newBuffer = new byte[_buffer.Length * 2];
        for (var i = 0; i < _count; i++)
            newBuffer[i] = Peek(i);

        _buffer = newBuffer;
        _head = 0;
        _tail = _count;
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
