using Xunit;
using GalaxyBudsStudio.Protocol;
using GalaxyBudsStudio.Services;

namespace GalaxyBudsStudio.Protocol.Tests;

public sealed class Buds3FeStreamParserTests
{
    [Fact]
    public void ParsesExtendedBatteryFrameAcrossPartialReads()
    {
        var payload = new byte[8];
        payload[2] = 55;
        payload[3] = 66;
        payload[7] = 77;
        var frame = Buds3FeProtocol.BuildFrame(0x61, payload);
        var parser = new Buds3FeStreamParser();

        Assert.Empty(parser.Feed(frame.AsSpan(0, 5)));
        var result = Assert.Single(parser.Feed(frame.AsSpan(5)));

        Assert.Equal(55, result.Left);
        Assert.Equal(66, result.Right);
        Assert.Equal(77, result.Case);
        Assert.Equal((byte)0x61, result.MessageId);
    }

    [Fact]
    public void ParsesStatusBatteryFrameAndTreatsZeroAsUnavailable()
    {
        var payload = new byte[7];
        payload[1] = 34;
        payload[2] = 0;
        payload[6] = 81;
        var parser = new Buds3FeStreamParser();

        var result = Assert.Single(parser.Feed(Buds3FeProtocol.BuildFrame(0x60, payload)));

        Assert.Equal(34, result.Left);
        Assert.Null(result.Right);
        Assert.Equal(81, result.Case);
    }

    [Fact]
    public void RejectsFrameWithInvalidCrc()
    {
        var payload = new byte[8];
        payload[2] = 40;
        payload[3] = 50;
        payload[7] = 60;
        var frame = Buds3FeProtocol.BuildFrame(0x61, payload);
        frame[4] ^= 0x01;
        var parser = new Buds3FeStreamParser();

        Assert.Empty(parser.Feed(frame));
    }

    [Fact]
    public async Task UnverifiedNoiseCommandIsNotReportedAsSuccess()
    {
        using var bluetooth = new BluetoothRfcommClient();
        var manager = new DeviceCommandManager(bluetooth);

        var result = await manager.SetNoiseModeAsync(1);

        Assert.Equal(DeviceCommandStatus.Failed, result.Status);
        Assert.False(result.CommandTransmitted);
    }

    [Fact]
    public void SkipsNoiseBeforeValidFrame()
    {
        var payload = new byte[8];
        payload[2] = 21;
        payload[3] = 22;
        payload[7] = 23;
        var frame = Buds3FeProtocol.BuildFrame(0x61, payload);
        var bytes = new byte[] { 0x00, 0xAA, 0x10 }.Concat(frame).ToArray();
        var parser = new Buds3FeStreamParser();

        var result = Assert.Single(parser.Feed(bytes));

        Assert.Equal(21, result.Left);
        Assert.Equal(22, result.Right);
        Assert.Equal(23, result.Case);
    }
}
