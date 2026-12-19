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
    private DynamicIslandWindow? _islandWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _themeService = new ThemeService();

        _islandWindow = new DynamicIslandWindow();
        _islandWindow.Show();

        try
        {
            HotkeyManager.Current.AddOrReplace(
                AppConstants.HotKey.ToggleDeckName,
                new KeyGesture(Key.Space, ModifierKeys.Alt),
                OnGlobalHotkeyPressed);
        }
        catch (HotkeyAlreadyRegisteredException)
        {
            _islandWindow.ShowNotification(new IslandNotification(
                IslandPriority.Alert,
                PixelExpression.Warning,
                HotkeyConflictTitle,
                HotkeyConflictSubtitle
            ));
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        HotkeyManager.Current.Remove(AppConstants.HotKey.ToggleDeckName);
        base.OnExit(e);
    }

    private void OnGlobalHotkeyPressed(object? sender, HotkeyEventArgs e)
    {
        e.Handled = true;
        _islandWindow?.ShowNotification(new IslandNotification(
            IslandPriority.AiThinking,
            PixelExpression.Thinking,
            HotkeyTriggerTitle,
            HotkeyTriggerSubtitle
        ));
    }
}

