using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using GalaxyBudsStudio.Services;
using GalaxyBudsStudio.Protocol;

namespace GalaxyBudsStudio;

public partial class MainWindow : Window
{
    private static readonly string ProfileDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GalaxyBudsStudio", "Profiles");

    [DllImport("user32.dll", SetLastError = true)]
    private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);
    private const uint KeyUpFlag = 0x0002;
    private const byte VkMediaNext = 0xB0, VkMediaPrevious = 0xB1, VkMediaPlayPause = 0xB3;
    private const byte VkVolumeMute = 0xAD, VkVolumeDown = 0xAE, VkVolumeUp = 0xAF;

    private readonly BluetoothRfcommClient _bluetooth = new();
    private IReadOnlyList<BluetoothDeviceEntry> _pairedDevices = Array.Empty<BluetoothDeviceEntry>();
    private string _lastBluetoothError = "לא נרשמה שגיאה.";
    private bool _loadingAppearance = true;
    private static readonly string AppearancePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GalaxyBudsStudio", "appearance.txt");

    public MainWindow()
    {
        InitializeComponent();
        AppearanceTheme.SelectedIndex = 0;
        AppearanceAccent.SelectedIndex = 0;
        LoadAppearance();
        _loadingAppearance = false;
        ApplyAppearance();
        NoiseMode.SelectedIndex = 0;
        LongTouch.SelectedIndex = 0;
        DoubleTouch.SelectedIndex = 0;
        Directory.CreateDirectory(ProfileDirectory);
        Loaded += (_, _) => RefreshBluetoothDevices();
        Closed += (_, _) => _bluetooth.Dispose();
    }


    private void Appearance_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingAppearance || AppearanceTheme.SelectedIndex < 0 || AppearanceAccent.SelectedIndex < 0) return;
        ApplyAppearance();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AppearancePath)!);
            File.WriteAllText(AppearancePath, string.Join(Environment.NewLine, AppearanceTheme.SelectedIndex, AppearanceAccent.SelectedIndex));
        }
        catch (Exception ex) { MessageBox.Show("לא ניתן לשמור את העדפות התצוגה: " + ex.Message, "הגדרות תצוגה", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void AccentPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out var selected))
            AppearanceAccent.SelectedIndex = Math.Clamp(selected, 0, 8);
    }

    private void LoadAppearance()
    {
        try
        {
            if (!File.Exists(AppearancePath)) return;
            var values = File.ReadAllLines(AppearancePath);
            if (values.Length > 0 && int.TryParse(values[0], out var theme)) AppearanceTheme.SelectedIndex = Math.Clamp(theme, 0, 2);
            if (values.Length > 1 && int.TryParse(values[1], out var accent)) AppearanceAccent.SelectedIndex = Math.Clamp(accent, 0, 8);
        }
        catch { /* Use the default appearance if saved settings are unavailable. */ }
    }

    private void ApplyAppearance()
    {
        var themeIndex = AppearanceTheme.SelectedIndex;
        var dark = themeIndex != 0;
        var deep = themeIndex == 2;
        var accent = AppearanceAccent.SelectedIndex switch
        {
            1 => "#8064D8", 2 => "#008C95", 3 => "#149B62", 4 => "#D84A8C",
            5 => "#D68B00", 6 => "#F06464", 7 => "#596579", 8 => "#4D9BCB",
            _ => "#0381FE"
        };
        var panel = deep ? "#171C27" : dark ? "#222936" : "#FFFFFF";
        var background = deep ? "#090D15" : dark ? "#171D27" : "#F3F5F9";
        var primaryText = dark ? "#F2F4F8" : "#20232A";
        var mutedText = dark ? "#B4BECE" : "#687080";
        var border = dark ? "#3A4556" : "#E2E5EB";
        var accentColor = (Color)ColorConverter.ConvertFromString(accent);
        var panelColor = (Color)ColorConverter.ConvertFromString(panel);
        var tint = new SolidColorBrush(Blend(accentColor, panelColor, dark ? 0.28 : 0.90));
        Background = BrushFrom(background);
        AppHeader.Background = new LinearGradientBrush(Blend(accentColor, Colors.Black, 0.10), Blend(accentColor, panelColor, 0.16), 0);
        AppHeader.BorderBrush = BrushFrom(accent);
        AppTitle.Foreground = Brushes.White;
        AppSubtitle.Foreground = BrushFrom("#EAF2FF");
        ConnectionStatus.Foreground = BrushFrom("#F6FAFF");
        ApplyThemeToTree(this, dark, accent, panel, primaryText, mutedText, border, tint);
    }

    private static Color Blend(Color source, Color target, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromRgb((byte)(source.R * amount + target.R * (1 - amount)),
            (byte)(source.G * amount + target.G * (1 - amount)),
            (byte)(source.B * amount + target.B * (1 - amount)));
    }

    private static SolidColorBrush BrushFrom(string color) => new((Color)ColorConverter.ConvertFromString(color));

    private static void ApplyThemeToTree(DependencyObject node, bool dark, string accent, string panel,
        string primaryText, string mutedText, string border, Brush accentTint)
    {
        if (node is Border card)
        {
            if (IsColor(card.Background, "#FFFFFF")) card.Background = BrushFrom(panel);
            if (IsColor(card.Background, "#E9EDFF")) card.Background = accentTint;
            if (IsColor(card.BorderBrush, "#E2E5EB") || IsColor(card.BorderBrush, "#E1E5EC")) card.BorderBrush = BrushFrom(border);
        }
        if (node is Control control)
        {
            if (IsColor(control.Background, "#FFFFFF")) control.Background = BrushFrom(panel);
            if (IsColor(control.Background, "#4656A8") || IsColor(control.Background, "#5968B5")) control.Background = BrushFrom(accent);
            if (IsColor(control.Foreground, "#20232A") || IsColor(control.Foreground, "#171923")) control.Foreground = BrushFrom(primaryText);
        }
        if (node is TextBlock text)
        {
            if (IsColor(text.Foreground, "#20232A") || IsColor(text.Foreground, "#171923")) text.Foreground = BrushFrom(primaryText);
            if (IsColor(text.Foreground, "#4656A8") || IsColor(text.Foreground, "#5968B5")) text.Foreground = BrushFrom(accent);
            if (IsColor(text.Foreground, "#687080") || IsColor(text.Foreground, "#6B7280") || IsColor(text.Foreground, "#525B6B")) text.Foreground = BrushFrom(mutedText);
        }
        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++) ApplyThemeToTree(VisualTreeHelper.GetChild(node, i), dark, accent, panel, primaryText, mutedText, border, accentTint);
    }

    private static bool IsColor(Brush? brush, string hex) =>
        brush is SolidColorBrush solid && solid.Color == (Color)ColorConverter.ConvertFromString(hex);

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, NavigationTabs) || NavigationTabs.SelectedContent is not UIElement page) return;
        page.Opacity = 0;
        page.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
    }

    private static void SendMediaKey(byte key)
    {
        keybd_event(key, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, KeyUpFlag, UIntPtr.Zero);
    }
    private void PlayPause_Click(object sender, RoutedEventArgs e) => SendMediaKey(VkMediaPlayPause);