using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using GalaxyBudsStudio.Services;
using GalaxyBudsStudio.Protocol;

namespace GalaxyBudsStudio;

public partial class MainWindow : Window
{
    private static readonly string ProfileDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GalaxyBudsStudio", "Profiles");

    [DllImport("user32.dll", SetLastError = true)]
    private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);
    private const uint KeyUp = 0x0002;
    private const byte VkMediaNext = 0xB0, VkMediaPrevious = 0xB1, VkMediaPlayPause = 0xB3;
    private const byte VkVolumeMute = 0xAD, VkVolumeDown = 0xAE, VkVolumeUp = 0xAF;

    private readonly BluetoothRfcommClient _bluetooth = new();
    private IReadOnlyList<BluetoothDeviceEntry> _pairedDevices = Array.Empty<BluetoothDeviceEntry>();

    public MainWindow()
    {
        InitializeComponent();
        NoiseMode.SelectedIndex = 0;
        LongTouch.SelectedIndex = 0;
        DoubleTouch.SelectedIndex = 0;
        Directory.CreateDirectory(ProfileDirectory);
        Loaded += (_, _) => RefreshBluetoothDevices();
        Closed += (_, _) => _bluetooth.Dispose();
    }

    private static void SendMediaKey(byte key)
    {
        keybd_event(key, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, KeyUp, UIntPtr.Zero);
    }
    private void PlayPause_Click(object sender, RoutedEventArgs e) => SendMediaKey(VkMediaPlayPause);
    private void Next_Click(object sender, RoutedEventArgs e) => SendMediaKey(VkMediaNext);
    private void Previous_Click(object sender, RoutedEventArgs e) => SendMediaKey(VkMediaPrevious);
    private void VolumeUp_Click(object sender, RoutedEventArgs e) => SendMediaKey(VkVolumeUp);
    private void VolumeDown_Click(object sender, RoutedEventArgs e) => SendMediaKey(VkVolumeDown);
    private void Mute_Click(object sender, RoutedEventArgs e) => SendMediaKey(VkVolumeMute);

    private void Bluetooth_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:bluetooth");
    private void Sound_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:sound");
    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshBluetoothDevices();

    private void RefreshBluetoothDevices()
    {
        try
        {
            _pairedDevices = BluetoothRfcommClient.FindPairedDevices()
                .Where(d => d.Name.Contains("Buds", StringComparison.OrdinalIgnoreCase)
                         || d.Name.Contains("Galaxy", StringComparison.OrdinalIgnoreCase)).ToArray();
            DevicePicker.ItemsSource = _pairedDevices;
            if (_pairedDevices.Count > 0) DevicePicker.SelectedIndex = 0;
            ConnectionStatus.Text = _pairedDevices.Count == 0
                ? "לא נמצאו אוזניות Galaxy מצומדות. בצע צימוד בהגדרות Bluetooth של Windows."
                : $"נמצאו {_pairedDevices.Count} התקני Galaxy מצומדים. בחר את האוזניות ולחץ התחבר.";
        }
        catch (Exception ex) { ConnectionStatus.Text = "סריקת Bluetooth נכשלה: " + ex.Message; }
    }

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (DevicePicker.SelectedItem is not BluetoothDeviceEntry device)
        { ConnectionStatus.Text = "בחר התקן Bluetooth מהרשימה."; return; }
        try
        {
            _bluetooth.Connect(device.Address, Buds3FeProtocol.ServiceUuid);
            ConnectionStatus.Text = $"נפתח ערוץ Bluetooth לאוזניות {device.Name}. הפקודות עדיין ניסיוניות ולא אומתו מול חומרה.";
        }
        catch (Exception ex) { ConnectionStatus.Text = "החיבור נכשל: " + ex.Message; }
    }

    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        _bluetooth.Disconnect();
        ConnectionStatus.Text = "החיבור נותק.";
    }

    private void NoiseMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_bluetooth.IsConnected || NoiseMode.SelectedIndex < 0) return;
        try
        {
            // Buds3 FE protocol enum: Off=0, ANC=1, Ambient=2.
            var mode = NoiseMode.SelectedIndex switch { 0 => 1, 1 => 2, _ => 0 };
            _bluetooth.Send(Buds3FeProtocol.SetNoiseMode(mode));
            ConnectionStatus.Text = "פקודת מצב שמע נשלחה. יש לאמת את התוצאה באוזניות.";
        }
        catch (Exception ex) { ConnectionStatus.Text = "שליחת מצב השמע נכשלה: " + ex.Message; }
    }

    private static void OpenSettings(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Galaxy Buds Studio", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private AppProfile CaptureProfile() => new()
    {
        Name = ProfileName.Text.Trim(),
        NoiseMode = SelectedText(NoiseMode),
        Bass = BassSlider.Value,
        Mid = MidSlider.Value,
        Treble = TrebleSlider.Value,
        LongTouch = SelectedText(LongTouch),
        DoubleTouch = SelectedText(DoubleTouch),
        SavedAt = DateTimeOffset.Now
    };

    private static string SelectedText(ComboBox combo) =>
        (combo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

    private static void SetSelection(ComboBox combo, string value)
    {
        foreach (var item in combo.Items.Cast<ComboBoxItem>())
            if (string.Equals(item.Content?.ToString(), value, StringComparison.Ordinal)) { combo.SelectedItem = item; return; }
    }

    private string ProfilePath()
    {
        var safe = string.Join("_", (ProfileName.Text ?? "profile").Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(safe)) safe = "profile";
        return Path.Combine(ProfileDirectory, safe + ".json");
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = CaptureProfile();
            File.WriteAllText(ProfilePath(), JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true }));
            ProfileStatus.Text = $"הפרופיל נשמר במחשב: {Path.GetFileName(ProfilePath())}";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "שמירת פרופיל", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void LoadProfile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = ProfilePath();
            if (!File.Exists(path)) { ProfileStatus.Text = "לא נמצא פרופיל בשם הזה."; return; }
            var profile = JsonSerializer.Deserialize<AppProfile>(File.ReadAllText(path));
            if (profile is null) { ProfileStatus.Text = "קובץ הפרופיל אינו תקין."; return; }
            ProfileName.Text = profile.Name;
            SetSelection(NoiseMode, profile.NoiseMode);
            BassSlider.Value = profile.Bass; MidSlider.Value = profile.Mid; TrebleSlider.Value = profile.Treble;
            SetSelection(LongTouch, profile.LongTouch); SetSelection(DoubleTouch, profile.DoubleTouch);
            ProfileStatus.Text = "הפרופיל נטען. ההעדפות נטענו לממשק בלבד ולא נשלחו לאוזניות.";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "טעינת פרופיל", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void ProfilesFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(ProfileDirectory);
        Process.Start(new ProcessStartInfo("explorer.exe", ProfileDirectory) { UseShellExecute = true });
    }
}

public sealed class AppProfile
{
    public string Name { get; set; } = "";
    public string NoiseMode { get; set; } = "";
    public double Bass { get; set; }
    public double Mid { get; set; }
    public double Treble { get; set; }
    public string LongTouch { get; set; } = "";
    public string DoubleTouch { get; set; } = "";
    public DateTimeOffset SavedAt { get; set; }
}
