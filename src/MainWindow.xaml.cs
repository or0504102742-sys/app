using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Microsoft.Win32;
using GalaxyBudsStudio.Services;
using GalaxyBudsStudio.Protocol;
using Wpf.Ui.Appearance;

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
    private readonly DeviceCommandManager _commands;
    private readonly BudsCopilotService _copilot = new();
    private readonly LocalAiProviderService _aiService = new();
    private List<LocalAiEndpointInfo> _discoveredEndpoints = [];
    private LocalAiEndpointInfo? _selectedEndpoint;
    private bool _refreshingAiEndpoints;
    private IReadOnlyList<BluetoothDeviceEntry> _pairedDevices = Array.Empty<BluetoothDeviceEntry>();
    private string _lastBluetoothError = "לא נרשמה שגיאה.";
    private bool _loadingAppearance = true;
    private readonly Dictionary<(DependencyObject Node, string Property), Color> _originalThemeColors = new();
    private static readonly string AppearancePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GalaxyBudsStudio", "appearance.txt");

    public MainWindow()
    {
        InitializeComponent();
        _commands = new DeviceCommandManager(_bluetooth);
        UpdateNavigationSelection(NavigationTabs.SelectedIndex);
        _bluetooth.BatteryUpdated += status => Dispatcher.Invoke(() =>
        {
            LeftBatteryValue.Text = status.Left is int left ? $"{left}%" : "לא זמין";
            RightBatteryValue.Text = status.Right is int right ? $"{right}%" : "לא זמין";
            CaseBatteryValue.Text = status.Case is int caseLevel ? $"{caseLevel}%" : "לא זמין";
            LeftBatteryProgress.Value = Math.Clamp(status.Left ?? 0, 0, 100);
            RightBatteryProgress.Value = Math.Clamp(status.Right ?? 0, 0, 100);
            CaseBatteryProgress.Value = Math.Clamp(status.Case ?? 0, 0, 100);
            LeftBatteryProgress.Opacity = status.Left.HasValue ? 1.0 : 0.28;
            RightBatteryProgress.Opacity = status.Right.HasValue ? 1.0 : 0.28;
            CaseBatteryProgress.Opacity = status.Case.HasValue ? 1.0 : 0.28;
            OverviewLeftBatteryValue.Text = status.Left is int overviewLeft ? $"{overviewLeft}%" : "לא זמין";
            OverviewRightBatteryValue.Text = status.Right is int overviewRight ? $"{overviewRight}%" : "לא זמין";
            OverviewCaseBatteryValue.Text = status.Case is int overviewCase ? $"{overviewCase}%" : "לא זמין";
            OverviewLeftBatteryArc.Data = CreateBatteryArc(status.Left);
            OverviewRightBatteryArc.Data = CreateBatteryArc(status.Right);
            OverviewCaseBatteryArc.Data = CreateBatteryArc(status.Case);
            OverviewLeftBatteryProgress.Value = Math.Clamp(status.Left ?? 0, 0, 100);
            OverviewRightBatteryProgress.Value = Math.Clamp(status.Right ?? 0, 0, 100);
            OverviewCaseBatteryProgress.Value = Math.Clamp(status.Case ?? 0, 0, 100);
            OverviewCaseBatteryProgress.Opacity = status.Case.HasValue ? 1.0 : 0.28;
            OverviewLeftBatteryProgress.Opacity = status.Left.HasValue ? 1.0 : 0.28;
            OverviewRightBatteryProgress.Opacity = status.Right.HasValue ? 1.0 : 0.28;
            OneUiLeftBatteryValue.Text = status.Left is int oneLeft ? $"{oneLeft}%" : "לא זמין";
            OneUiRightBatteryValue.Text = status.Right is int oneRight ? $"{oneRight}%" : "לא זמין";
            OneUiCaseBatteryValue.Text = status.Case is int oneCase ? $"{oneCase}%" : "לא זמין";
            OneUiLeftBatteryProgress.Value = Math.Clamp(status.Left ?? 0, 0, 100);
            OneUiRightBatteryProgress.Value = Math.Clamp(status.Right ?? 0, 0, 100);
            OneUiCaseBatteryProgress.Value = Math.Clamp(status.Case ?? 0, 0, 100);
            OneUiLeftBatteryProgress.Opacity = status.Left.HasValue ? 1.0 : 0.28;
            OneUiRightBatteryProgress.Opacity = status.Right.HasValue ? 1.0 : 0.28;
            OneUiCaseBatteryProgress.Opacity = status.Case.HasValue ? 1.0 : 0.28;
            HoloLeftBatteryValue.Text = status.Left is int holoLeft ? $"{holoLeft}%" : "לא זמין";
            HoloRightBatteryValue.Text = status.Right is int holoRight ? $"{holoRight}%" : "לא זמין";
            HoloCaseBatteryValue.Text = status.Case is int holoCase ? $"{holoCase}%" : "לא זמין";
            HoloLeftBatteryProgress.Value = Math.Clamp(status.Left ?? 0, 0, 100);
            HoloRightBatteryProgress.Value = Math.Clamp(status.Right ?? 0, 0, 100);
            HoloCaseBatteryProgress.Value = Math.Clamp(status.Case ?? 0, 0, 100);
            HoloLeftBatteryProgress.Opacity = status.Left.HasValue ? 1.0 : 0.28;
            HoloRightBatteryProgress.Opacity = status.Right.HasValue ? 1.0 : 0.28;
            HoloCaseBatteryProgress.Opacity = status.Case.HasValue ? 1.0 : 0.28;
        });
        AppearanceTheme.SelectedIndex = 0;
        AppearanceAccent.SelectedIndex = 0;
        LoadAppearance();
        _loadingAppearance = false;
        ApplyAppearance();
        NoiseMode.SelectedIndex = 0;
        LongTouch.SelectedIndex = 0;
        DoubleTouch.SelectedIndex = 0;
        Directory.CreateDirectory(ProfileDirectory);
        Loaded += async (_, _) =>
        {
            ApplyAppearance();
            RefreshBluetoothDevices();
            await RefreshAiEndpointsAsync();
        };
        Closed += (_, _) => { _bluetooth.Dispose(); _aiService.Dispose(); };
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

    private void ThemePreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button button &&
            int.TryParse(button.Tag?.ToString(), out var themeIndex))
            AppearanceTheme.SelectedIndex = Math.Clamp(themeIndex, 0, 2);
    }

    private void ApplyAppearance()
    {
        var themeIndex = Math.Clamp(AppearanceTheme.SelectedIndex, 0, 2);
        var accent = AppearanceAccent.SelectedIndex switch
        {
            1 => "#8064D8", 2 => "#008C95", 3 => "#149B62", 4 => "#D84A8C",
            5 => "#D68B00", 6 => "#F06464", 7 => "#596579", 8 => "#4D9BCB",
            _ => themeIndex == 2 ? "#A58BFF" : "#0381FE"
        };
        var (background, panel, panelAlt, primaryText, mutedText, border, secondaryAccent) = themeIndex switch
        {
            1 => ("#F2F5FA", "#FFFFFF", "#F7F9FD", "#141C2B", "#647287", "#E1E7F0", "#2A9D9A"),
            2 => ("#090817", "#17132E", "#211B43", "#F7F2FF", "#C2B5E3", "#55468B", "#45D8EA"),
            _ => ("#050B1B", "#101B38", "#17264A", "#F5F8FF", "#A9BCD6", "#315B8D", "#51D8D0")
        };
        var accentColor = (Color)ColorConverter.ConvertFromString(accent);
        var wpfTheme = themeIndex == 1 ? ApplicationTheme.Light : ApplicationTheme.Dark;
        ApplicationThemeManager.Apply(wpfTheme);
        ApplicationAccentColorManager.Apply(accentColor, wpfTheme);
        var panelColor = (Color)ColorConverter.ConvertFromString(panel);
        var tint = new SolidColorBrush(Blend(accentColor, panelColor, themeIndex == 1 ? 0.92 : 0.22));

        SetGradientResource("HeroGlassBackground", themeIndex switch
        {
            1 => new[] { "#FFFFFF", "#F4F7FC", "#EAF2FC" },
            2 => new[] { "#30245B", "#17132E", "#102B4A" },
            _ => new[] { "#1B2B50", "#111D39", "#182C4B" }
        });
        SetGradientResource("GlassPanelBackground", themeIndex switch
        {
            1 => new[] { "#FFFFFF", "#F7F9FD" },
            2 => new[] { "#211B43", "#151127" },
            _ => new[] { "#192B49", "#101B32" }
        });
        Resources["GlassShadow"] = new DropShadowEffect
        {
            Color = (Color)ColorConverter.ConvertFromString(themeIndex == 2 ? "#A58BFF" : accent),
            BlurRadius = themeIndex == 1 ? 30 : themeIndex == 2 ? 34 : 24,
            ShadowDepth = 0,
            Opacity = themeIndex == 1 ? 0.12 : 0.24
        };
        Resources["SoftGlassShadow"] = new DropShadowEffect
        {
            Color = (Color)ColorConverter.ConvertFromString(themeIndex == 1 ? "#8091A8" : "#000000"),
            BlurRadius = themeIndex == 1 ? 24 : 20,
            ShadowDepth = themeIndex == 1 ? 3 : 5,
            Opacity = themeIndex == 1 ? 0.12 : 0.28
        };

        CyberDashboard.Visibility = themeIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
        OneUiDashboard.Visibility = themeIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        HolographicDashboard.Visibility = themeIndex == 2 ? Visibility.Visible : Visibility.Collapsed;

        Background = BrushFrom(background);
        AppTitle.Foreground = BrushFrom(primaryText);
        ConnectionStatus.Foreground = BrushFrom(mutedText);
        Resources["ThemeBackgroundBrush"] = BrushFrom(background);
        Resources["ThemePanelBrush"] = BrushFrom(panel);
        Resources["ThemePanelAltBrush"] = BrushFrom(panelAlt);
        Resources["ThemeTextBrush"] = BrushFrom(primaryText);
        Resources["ThemeMutedBrush"] = BrushFrom(mutedText);
        Resources["ThemeBorderBrush"] = BrushFrom(border);
        Resources["ThemeAccentBrush"] = BrushFrom(accent);
        Resources["ThemeSecondaryAccentBrush"] = BrushFrom(secondaryAccent);
        ApplyThemeToTree(this, themeIndex, accent, secondaryAccent, panel, panelAlt,
            primaryText, mutedText, border, tint);
        AppTitle.Foreground = BrushFrom(primaryText);
        ConnectionStatus.Foreground = BrushFrom(mutedText);
        UpdateNavigationSelection(NavigationTabs.SelectedIndex);
    }

    private static Geometry CreateBatteryArc(int? percentage)
    {
        if (percentage is null || percentage.Value <= 0) return Geometry.Empty;
        var value = Math.Clamp(percentage.Value, 0, 100);
        const double center = 52;
        const double radius = 43;
        var sweep = Math.Min(359.9, 360.0 * value / 100.0);
        var radians = (-90.0 + sweep) * Math.PI / 180.0;
        var end = new Point(center + radius * Math.Cos(radians), center + radius * Math.Sin(radians));
        var figure = new PathFigure { StartPoint = new Point(center, center - radius), IsClosed = false };
        figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, sweep > 180,
            SweepDirection.Clockwise, true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static Color Blend(Color source, Color target, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromRgb(
            (byte)(source.R * amount + target.R * (1 - amount)),
            (byte)(source.G * amount + target.G * (1 - amount)),
            (byte)(source.B * amount + target.B * (1 - amount)));
    }

    private static SolidColorBrush BrushFrom(string color) =>
        new((Color)ColorConverter.ConvertFromString(color));

    private void SetGradientResource(string key, string[] colors)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        for (var i = 0; i < colors.Length; i++)
        {
            var offset = colors.Length == 1 ? 0 : (double)i / (colors.Length - 1);
            brush.GradientStops.Add(new GradientStop(
                (Color)ColorConverter.ConvertFromString(colors[i]), offset));
        }
        Resources[key] = brush;
    }

    private void ApplyThemeToTree(DependencyObject node, int themeIndex, string accent,
        string secondaryAccent, string panel, string panelAlt, string primaryText,
        string mutedText, string border, Brush accentTint)
    {
        Color Original(Brush? brush, string property)
        {
            if (brush is not SolidColorBrush solid) return Colors.Transparent;
            var key = (node, property);
            if (!_originalThemeColors.TryGetValue(key, out var original))
            {
                original = solid.Color;
                _originalThemeColors[key] = original;
            }
            return original;
        }

        bool IsAccentColor(Color color)
        {
            var maximum = Math.Max(color.R, Math.Max(color.G, color.B));
            var minimum = Math.Min(color.R, Math.Min(color.G, color.B));
            return maximum - minimum > 75;
        }

        string SurfaceFor(Color source)
        {
            var luminance = (0.2126 * source.R + 0.7152 * source.G + 0.0722 * source.B) / 255.0;
            if (IsAccentColor(source) && luminance > 0.20) return accent;
            if (luminance < 0.12) return themeIndex == 1 ? panelAlt : panel;
            if (luminance < 0.38) return panel;
            return panelAlt;
        }

        if (node is Border card)
        {
            var source = Original(card.Background, "Border.Background");
            if (card.Background is SolidColorBrush && source != Colors.Transparent)
                card.Background = BrushFrom(SurfaceFor(source));

            var edge = Original(card.BorderBrush, "Border.BorderBrush");
            if (card.BorderBrush is SolidColorBrush && edge != Colors.Transparent)
                card.BorderBrush = BrushFrom(IsAccentColor(edge) ? accent : border);

            card.CornerRadius = themeIndex switch
            {
                1 => new CornerRadius(22),
                2 => new CornerRadius(26),
                _ => new CornerRadius(18)
            };
            if (card.Effect is DropShadowEffect)
            {
                card.Effect = new DropShadowEffect
                {
                    Color = (Color)ColorConverter.ConvertFromString(
                        themeIndex == 2 ? "#8E70E8" : themeIndex == 1 ? "#8295AE" : accent),
                    BlurRadius = themeIndex == 1 ? 22 : themeIndex == 2 ? 32 : 24,
                    ShadowDepth = themeIndex == 1 ? 3 : 5,
                    Opacity = themeIndex == 1 ? 0.12 : 0.22
                };
            }
        }

        if (node is Control control)
        {
            var source = Original(control.Background, "Control.Background");
            if (control.Background is SolidColorBrush && source != Colors.Transparent)
                control.Background = BrushFrom(SurfaceFor(source));

            var foreground = Original(control.Foreground, "Control.Foreground");
            if (control.Foreground is SolidColorBrush && foreground != Colors.Transparent)
                control.Foreground = BrushFrom(foreground.R > 225 && foreground.G > 225 && foreground.B > 225
                    ? primaryText : mutedText);

            if (control is ProgressBar progress)
            {
                progress.Foreground = BrushFrom(accent);
                progress.Background = BrushFrom(panelAlt);
            }
        }

        if (node is TextBlock text)
        {
            var source = Original(text.Foreground, "TextBlock.Foreground");
            if (text.Foreground is SolidColorBrush && source != Colors.Transparent)
            {
                var luminance = (0.2126 * source.R + 0.7152 * source.G + 0.0722 * source.B) / 255.0;
                var nearWhite = source.R > 225 && source.G > 225 && source.B > 225;
                text.Foreground = BrushFrom(nearWhite ? primaryText :
                    IsAccentColor(source) && luminance > 0.25 ? secondaryAccent : mutedText);
            }
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
            ApplyThemeToTree(VisualTreeHelper.GetChild(node, i), themeIndex, accent,
                secondaryAccent, panel, panelAlt, primaryText, mutedText, border, accentTint);
    }

    private static bool IsColor(Brush? brush, string hex) =>
        brush is SolidColorBrush solid && solid.Color == (Color)ColorConverter.ConvertFromString(hex);

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out var index)
            && index >= 0 && index < NavigationTabs.Items.Count)
            NavigationTabs.SelectedIndex = index;
    }

    private void UpdateNavigationSelection(int selectedIndex)
    {
        if (NavigationButtons is null) return;
        foreach (var button in NavigationButtons.Children.OfType<Button>())
        {
            var selected = int.TryParse(button.Tag?.ToString(), out var index) && index == selectedIndex;
            button.Background = selected
                ? Resources["ThemeAccentBrush"] as Brush ?? BrushFrom("#0381FE")
                : Resources["ThemePanelAltBrush"] as Brush ?? BrushFrom("#17264A");
            button.BorderBrush = Resources["ThemeBorderBrush"] as Brush ?? BrushFrom("#315B8D");
        }
    }

    private void OpenNoisePage_Click(object sender, RoutedEventArgs e) => NavigationTabs.SelectedIndex = 2;
    private void OpenEqualizerPage_Click(object sender, RoutedEventArgs e) => NavigationTabs.SelectedIndex = 5;
    private void OpenFindPage_Click(object sender, RoutedEventArgs e) => NavigationTabs.SelectedIndex = 7;
    private void OpenTouchPage_Click(object sender, RoutedEventArgs e) => NavigationTabs.SelectedIndex = 3;
    private void OpenSettingsPage_Click(object sender, RoutedEventArgs e) => NavigationTabs.SelectedIndex = 8;
    private void OpenProfilesPage_Click(object sender, RoutedEventArgs e) => NavigationTabs.SelectedIndex = 6;

    private void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, NavigationTabs) || NavigationTabs.SelectedContent is not UIElement page) return;
        UpdateNavigationSelection(NavigationTabs.SelectedIndex);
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
        catch (Exception ex)
        {
            _lastBluetoothError = "סריקת Bluetooth: " + ex;
            ConnectionStatus.Text = "סריקת Bluetooth נכשלה: " + ex.Message;
        }
    }

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (DevicePicker.SelectedItem is not BluetoothDeviceEntry device)
        { ConnectionStatus.Text = "בחר התקן Bluetooth מהרשימה."; return; }
        try
        {
            _bluetooth.Connect(device.Address, Buds3FeProtocol.ServiceUuid);
            ConnectionStatus.Text = $"מחובר לערוץ Bluetooth של {device.Name}. ממתין לנתוני סוללה מהאוזניות; פקודות שליטה עדיין דורשות אימות.";
        }
        catch (Exception ex)
        {
            _lastBluetoothError = "חיבור RFCOMM: " + ex;
            ConnectionStatus.Text = "החיבור נכשל: " + ex.Message;
        }
    }

    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        _bluetooth.Disconnect();
        ConnectionStatus.Text = "החיבור נותק.";
    }

    private async void NoiseMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NoiseMode.SelectedIndex < 0 || _commands is null) return;
        var result = await _commands.SetNoiseModeAsync(NoiseMode.SelectedIndex);
        ConnectionStatus.Text = result.Status switch
        {
            DeviceCommandStatus.Failed => "Failed · " + result.Message,
            DeviceCommandStatus.CannotVerify => "Cannot Verify · " + result.Message,
            _ => "Success · " + result.Message
        };
    }

    private async void CopilotSend_Click(object sender, RoutedEventArgs e)
    {
        var question = CopilotPrompt.Text.Trim();
        if (string.IsNullOrWhiteSpace(question)) return;
        CopilotPrompt.Clear();
        CopilotConversation.Text += $"\\n\\nאתה: {question}\\n";
        CopilotEngineStatus.Text = "העוזר חושב…";
        try
        {
            var diagnostics = $"ערוץ RFCOMM פתוח לפי התוכנה: {(_bluetooth.IsConnected ? "כן" : "לא")}; התקנים מצומדים שנמצאו: {_pairedDevices.Count}; התקן נבחר: {(DevicePicker.SelectedItem as BluetoothDeviceEntry)?.Name ?? "לא נבחר"}; שגיאה אחרונה: {_lastBluetoothError}";
            if (_selectedEndpoint is not null && AiModelCombo.SelectedItem is string selectedModel)
            {
                var answer = await _aiService.AskAsync(_selectedEndpoint, selectedModel, question);
                CopilotConversation.Text += $"Copilot ({_selectedEndpoint.DisplayName} · {selectedModel}): {answer}\\n";
                CopilotEngineStatus.Text = $"{_selectedEndpoint.DisplayName} · {selectedModel}";
            }
            else
            {
                var result = await _copilot.AskAsync(question, diagnostics);
                CopilotConversation.Text += $"Copilot ({result.Engine}): {result.Reply}\\n";
                CopilotEngineStatus.Text = result.Engine;
            }
        }
        catch (Exception ex)
        {
            CopilotConversation.Text += $"Copilot: לא ניתן להשיב: {ex.Message}\\n";
            CopilotEngineStatus.Text = "שגיאה";
        }
    }

    private async Task RefreshAiEndpointsAsync()
    {
        if (_refreshingAiEndpoints) return;
        _refreshingAiEndpoints = true;
        AiServerStatusText.Text = "סורק שרתי AI מקומיים...";
        try
        {
            _discoveredEndpoints = await _aiService.DiscoverAvailableEndpointsAsync();
            AiEndpointCombo.ItemsSource = _discoveredEndpoints;
            AiEndpointCombo.DisplayMemberPath = nameof(LocalAiEndpointInfo.DisplayName);
            if (_discoveredEndpoints.Count > 0)
            {
                AiEndpointCombo.SelectedIndex = 0;
                _selectedEndpoint = _discoveredEndpoints[0];
                PopulateModelsForEndpoint(_selectedEndpoint);
                AiServerStatusText.Text = $"נמצאו {_discoveredEndpoints.Count} שרתים מקומיים. בחירת שרת אינה מעידה על חיבור לאוזניות.";
                AiServerStatusText.Foreground = Brushes.LightGreen;
            }
            else
            {
                _selectedEndpoint = null;
                AiModelCombo.ItemsSource = null;
                AiServerStatusText.Text = "לא זוהה Ollama או llama-server פעיל. אפשר להשתמש בעוזר המקומי הבסיסי.";
                AiServerStatusText.Foreground = Brushes.Salmon;
            }
        }
        catch (Exception ex)
        {
            _selectedEndpoint = null;
            AiModelCombo.ItemsSource = null;
            AiServerStatusText.Text = "סריקת AI נכשלה: " + ex.Message;
            AiServerStatusText.Foreground = Brushes.Salmon;
        }
        finally { _refreshingAiEndpoints = false; }
    }

    private void PopulateModelsForEndpoint(LocalAiEndpointInfo endpoint)
    {
        AiModelCombo.ItemsSource = endpoint.Models;
        AiModelCombo.SelectedIndex = endpoint.Models.Count > 0 ? 0 : -1;
    }

    private void AiEndpointCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AiEndpointCombo.SelectedItem is not LocalAiEndpointInfo endpoint) return;
        _selectedEndpoint = endpoint;
        PopulateModelsForEndpoint(endpoint);
        AiServerStatusText.Text = $"נבחר שרת מקומי: {endpoint.DisplayName}";
        AiServerStatusText.Foreground = Brushes.LightGreen;
    }

    private async void RefreshAiEndpoints_Click(object sender, RoutedEventArgs e) => await RefreshAiEndpointsAsync();

    private void CreateDiagnosticReport_Click(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<BluetoothDeviceEntry> foundDevices = Array.Empty<BluetoothDeviceEntry>();
        string scanResult;
        try
        {
            foundDevices = BluetoothRfcommClient.FindPairedDevices();
            scanResult = $"הסריקה הסתיימה בהצלחה. נמצאו {foundDevices.Count} התקנים מצומדים.";
        }
        catch (Exception ex)
        {
            scanResult = "סריקת ההתקנים נכשלה: " + ex;
            _lastBluetoothError = "סריקת אבחון: " + ex;
        }

        var selected = DevicePicker.SelectedItem as BluetoothDeviceEntry;
        var report = new StringBuilder();
        report.AppendLine("Galaxy Buds Studio - דוח אבחון");
        report.AppendLine("================================");
        report.AppendLine($"תאריך ושעה: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
        report.AppendLine($"גרסת Windows: {Environment.OSVersion}");
        report.AppendLine($"מהדורת מערכת: {RuntimeInformation.OSDescription}");
        report.AppendLine($"ארכיטקטורת מערכת: {(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")}");
        report.AppendLine($"סביבת .NET: {RuntimeInformation.FrameworkDescription}");
        report.AppendLine($"גרסת התוכנה: {typeof(MainWindow).Assembly.GetName().Version?.ToString() ?? "לא ידועה"}");
        report.AppendLine();
        report.AppendLine("[בדיקת Bluetooth]");
        report.AppendLine(scanResult);
        report.AppendLine($"התקנים שזוהו בסריקה: {foundDevices.Count}");
        foreach (var device in foundDevices)
        {
            var maskedAddress = BluetoothRfcommClient.FormatAddress(device.Address);
            if (maskedAddress.Length > 8) maskedAddress = "**:**:**:" + maskedAddress[^8..];
            report.AppendLine($"- {device.Name} | כתובת מוסתרת: {maskedAddress}");
        }
        report.AppendLine();
        report.AppendLine("[מצב התוכנה]");
        report.AppendLine($"ערוץ RFCOMM פתוח לפי התוכנה: {(_bluetooth.IsConnected ? "כן" : "לא")}");
        report.AppendLine($"התקן שנבחר בממשק: {(selected?.Name ?? "לא נבחר")}");
        report.AppendLine($"UUID שירות שנעשה בו שימוש: {Buds3FeProtocol.ServiceUuid}");
        report.AppendLine($"מצב שמע שנבחר בממשק: {SelectedText(NoiseMode)}");
        report.AppendLine();
        report.AppendLine("[שגיאה אחרונה שנרשמה]");
        report.AppendLine(_lastBluetoothError);
        report.AppendLine();
        report.AppendLine("[הערות]");
        report.AppendLine("- הדוח אינו כולל סיסמאות או תוכן אישי.");
        report.AppendLine("- כתובות Bluetooth מוסתרות חלקית.");
        report.AppendLine("- הדוח אינו מוכיח שהפקודות נתמכות בקושחת האוזניות.");
        report.AppendLine("- מומלץ לצרף תיאור קצר של מה שלא עובד ואת שלבי השחזור.");

        var dialog = new SaveFileDialog
        {
            Title = "שמירת דוח אבחון",
            Filter = "קובץ טקסט (*.txt)|*.txt",
            FileName = $"GalaxyBuds-Diagnostic-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            DefaultExt = ".txt",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, report.ToString(), new UTF8Encoding(true));
            MessageBox.Show("דוח האבחון נשמר בהצלחה. העלה את קובץ ה-TXT לשיחה כדי שאוכל לבדוק את הממצאים.",
                "דוח אבחון נשמר", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("שמירת הדוח נכשלה: " + ex.Message, "שגיאה", MessageBoxButton.OK, MessageBoxImage.Error);
        }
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