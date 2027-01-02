using System.Windows;
using System.Windows.Input;
using DECK.Constants;
using DECK.Models;
using DECK.Services;
using DECK.Views;
using NHotkey;
using NHotkey.Wpf;

namespace DECK;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private const string HotkeyConflictTitle = "HOTKEY CONFLICT";
    private const string HotkeyConflictSubtitle = "ALT+SPACE ALREADY IN USE";
    private const string HotkeyTriggerTitle = "HOTKEY TRIGGER";
    private const string HotkeyTriggerSubtitle = "CONTROL DECK (STAGE 2)";

    private IThemeService? _themeService;
    private ISettingsService? _settingsService;
    private IQuickLaunchService? _quickLaunchService;
    private ControlDeckWindow? _controlDeckWindow;
    private DynamicIslandWindow? _islandWindow;
    private ISystemMonitorService? _monitorService;
    private IProcessInspectorService? _inspectorService;
    private IMediaService? _mediaService;
    private ILyricsService? _lyricsService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _themeService = new ThemeService();

        _settingsService = new SettingsService();
        AppSettings initialSettings = _settingsService.LoadSettings();

        _themeService.ApplyTheme(initialSettings.Appearance.CurrentTheme);

        _quickLaunchService = new QuickLaunchService();
        _ = _quickLaunchService.LoadAsync();

        _islandWindow = new DynamicIslandWindow();
        _islandWindow.ApplyOpacity(initialSettings.Appearance.WindowOpacity);
        _islandWindow.ExpandRequested += OnExpandIslandRequest;
        _islandWindow.Show();

        _settingsService.SettingsChanged += OnSettingsChanged;

        _monitorService = new SystemMonitorService();
        _monitorService.Start();

        _inspectorService = new ProcessInspectorService(_settingsService, _monitorService);
        _inspectorService.SustainedOverloadDetected += OnSustainedOverloadDectected;
        _inspectorService.Start();

        _mediaService = new MediaService();
        _mediaService.MediaUpdated += OnMediaUpdated;
        _mediaService.Start();

        _lyricsService = new LyricsService();

        _controlDeckWindow = new ControlDeckWindow(_settingsService, _themeService, _quickLaunchService, _monitorService, _inspectorService, _mediaService, _lyricsService);

        RegisterGlobalHotkey(initialSettings.System.Hotkey);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        HotkeyManager.Current.Remove(AppConstants.HotKey.ToggleDeckName);

        if (_settingsService is not null)
            _settingsService.SettingsChanged -= OnSettingsChanged;

        _controlDeckWindow?.ForceClose();

        if (_inspectorService is not null)
            _inspectorService.SustainedOverloadDetected -= OnSustainedOverloadDectected;
        _inspectorService?.Dispose();

        _monitorService?.Dispose();

        _settingsService?.Dispose();

        _quickLaunchService?.Dispose();

        if (_mediaService is not null)
            _mediaService.MediaUpdated -= OnMediaUpdated;
        _mediaService?.Dispose();
        
        _lyricsService?.Dispose();

        base.OnExit(e);
    }

    private void ToggleControlDeck()
    {
        if (_controlDeckWindow is null) return;

        if (_controlDeckWindow.IsVisible)
            _controlDeckWindow.Hide();
        else
        {
            _controlDeckWindow.PositionBelowIsland();
            _controlDeckWindow.Show();
            _controlDeckWindow.Activate();
        }
    }

    private void RegisterGlobalHotkey(string hotkeyText)
    {
        ModifierKeys modifiers = ModifierKeys.Alt;
        Key key = Key.Space;

        if (_settingsService is not null && _settingsService.TryParseHotkey(
            hotkeyText,
            out ModifierKeys parsedMod,
            out Key parseKey))
        {
            modifiers = parsedMod;
            key = parseKey;
        }

        try
        {
            var gesture = new KeyGesture(key, modifiers);
            HotkeyManager.Current.AddOrReplace(
                AppConstants.HotKey.ToggleDeckName,
                gesture,
                OnGlobalHotkeyPressed);
        }
        catch (Exception e) when (e is HotkeyAlreadyRegisteredException or NotSupportedException or ArgumentException)
        {
            _islandWindow?.ShowNotification(new IslandNotification(
                IslandPriority.Alert,
                PixelExpression.Warning,
                HotkeyConflictTitle,
                HotkeyConflictSubtitle));
        }
    }

    private void OnGlobalHotkeyPressed(object? sender, HotkeyEventArgs e)
    {
        e.Handled = true;
        ToggleControlDeck();
    }

    private void OnExpandIslandRequest(object? sender, EventArgs e)
    {
        ToggleControlDeck();
    }

    private void OnSettingsChanged(object? sender, AppSettings settings)
    {
        _themeService?.ApplyTheme(settings.Appearance.CurrentTheme);
        _islandWindow?.ApplyOpacity(settings.Appearance.WindowOpacity);
        _controlDeckWindow?.ApplyOpacity(settings.Appearance.WindowOpacity);

        RegisterGlobalHotkey(settings.System.Hotkey);
    }

    private void OnSustainedOverloadDectected(object? sender, OverloadAlertInfo alert)
    {
        _islandWindow?.ShowNotification(new IslandNotification(
            IslandPriority.Alert,
            PixelExpression.Warning,
            $"{alert.MetricName} OVERLOAD {alert.CurrentPercent:F0}%",
            $"TOP: {alert.TopCulpritApp} ({alert.CulpritDetail})"
        ));
    }

    private void OnMediaUpdated(object? sender, MediaSessionSnapShot snap)
    {
        _islandWindow?.UpdateAmbientMusic(snap.HasSession && snap.IsPlaying, snap.Title, snap.Artist);
    }
}

