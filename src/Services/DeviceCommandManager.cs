namespace GalaxyBudsStudio.Services;

public enum DeviceCommandStatus { Success, Failed, CannotVerify }

public sealed record DeviceCommandResult(DeviceCommandStatus Status, string Message, bool CommandTransmitted = false);

/// <summary>
/// Safety gate for earbud commands. No command is transmitted until both a
/// supported command definition and a verified read-back path are available.
/// </summary>
public sealed class DeviceCommandManager
{
    private readonly BluetoothRfcommClient _bluetooth;

    public DeviceCommandManager(BluetoothRfcommClient bluetooth) =>
        _bluetooth = bluetooth ?? throw new ArgumentNullException(nameof(bluetooth));

    public Task<DeviceCommandResult> SetNoiseModeAsync(int mode, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (mode is < 0 or > 2)
            return Task.FromResult(new DeviceCommandResult(DeviceCommandStatus.Failed, "מצב שמע לא תקין."));
        return Task.FromResult(GuardUnverified("שינוי מצב ANC/Ambient"));
    }

    public Task<DeviceCommandResult> SetEqualizerAsync(IReadOnlyList<int> bands, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (bands is null || bands.Count != 9 || bands.Any(value => value is < -10 or > 10))
            return Task.FromResult(new DeviceCommandResult(DeviceCommandStatus.Failed, "ערכי האקולייזר אינם תקינים."));
        return Task.FromResult(GuardUnverified("כתיבת EQ"));
    }

    public Task<DeviceCommandResult> SetTouchLockAsync(bool locked, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GuardUnverified("שינוי נעילת מגע"));
    }

    private DeviceCommandResult GuardUnverified(string operation)
    {
        if (!_bluetooth.IsConnected)
            return new DeviceCommandResult(DeviceCommandStatus.Failed, operation + ": אין חיבור Bluetooth פעיל.");
        return new DeviceCommandResult(DeviceCommandStatus.CannotVerify,
            operation + ": הפקודה לא נשלחה. חסר מסלול אימות קריאה חוזרת מאומת ל-Buds3 FE.");
    }
}
