using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using DECK.Constants;
using DECK.Models;
using DECK.Services;

namespace DECK.Views
{
    public partial class ControlDeckWindow : Window
    {
        private readonly IThemeService _themeService;
        private readonly ISystemMonitorService _systemMonitorService;

        private bool _allowForceClose = false;

        public DeckModuleType ActiveModule { get; private set; } = DeckModuleType.QuickLaunch;

        public ControlDeckWindow(ISettingsService settingsService, IThemeService themeService, IQuickLaunchService quickLaunchService, ISystemMonitorService systemMonitorService, IProcessInspectorService inspectorService)
        {
            InitializeComponent();

            _themeService = themeService;
            _systemMonitorService = systemMonitorService;

            QuickLaunchModuleView.Initialize(quickLaunchService);

            SettingsModuleView.Initialize(settingsService, themeService);

            ApplyOpacity(settingsService.CurrentSettings.Appearance.WindowOpacity);

            SystemMonitorModuleView.Initialize(systemMonitorService, inspectorService, settingsService);
            
            SwitchModule(DeckModuleType.QuickLaunch);
        }

        public void ApplyOpacity(double opacity)
        {
            DeckShell.Opacity = Math.Clamp(
                opacity,
                AppConstants.SettingsDefaults.MinOpacity,
                AppConstants.SettingsDefaults.MaxOpacity);
        }

        public void ForceClose()
        {
            _allowForceClose = true;
            Close();
        }

        public void PositionBelowIsland()
        {
            Rect workArea = SystemParameters.WorkArea;
            Left = workArea.Left + (workArea.Width - Width) / 2.0;
            Top = workArea.Top + AppConstants.DeckWindow.TopOffsetFromIslandPx;
        }

        public void SwitchModule(DeckModuleType module)
        {
            TactileUiHelper.HighlightButtonByTag(ModuleTabsPanel, module.ToString());

            ActiveModule = module;
            ActiveModuleHeaderText.Text = $"MODULE // {module.ToString().ToUpperInvariant()}";

            QuickLaunchModuleView.Visibility = Visibility.Collapsed;
            SettingsModuleView.Visibility = Visibility.Collapsed;
            StandbyModulePanel.Visibility = Visibility.Collapsed;
            SystemMonitorModuleView.Visibility = Visibility.Collapsed;

            switch (module)
            {
                case DeckModuleType.QuickLaunch:
                    QuickLaunchModuleView.Visibility = Visibility.Visible;
                    break;

                case DeckModuleType.Settings:
                    SettingsModuleView.Visibility = Visibility.Visible;
                    break;

                case DeckModuleType.SystemMonitor:
                    SystemMonitorModuleView.Visibility = Visibility.Visible;
                    break;

                default:
                    StandbyModulePanel.Visibility = Visibility.Visible;
                    StandbyModuleTitleText.Text = $"{module.ToString().ToUpperInvariant()} // STANDBY";
                    StandbyModuleStageText.Text = "SCHEDULED FOR UPCOMING STAGE";
                    break;
            }

            _systemMonitorService.SetFastMode(IsVisible && ActiveModule == DeckModuleType.SystemMonitor);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            PositionBelowIsland();
        }

        private void OnWindowClosing(object? sender, CancelEventArgs e)
        {
            if (!_allowForceClose)
            {
                e.Cancel = true;
                _systemMonitorService.SetFastMode(false);
                Hide();
            }
        }

        private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void OnModuleTabClick(object sender, RoutedEventArgs e)
        {
            string? tag = (sender as FrameworkElement)?.Tag?.ToString();
            if (Enum.TryParse<DeckModuleType>(tag, ignoreCase: true, out DeckModuleType parsed))
                SwitchModule(parsed);
        }

        private void OnCycleThemeClick(object sender, RoutedEventArgs e)
        {
            if (_themeService is null) return;

            ThemeType[] themes = Enum.GetValues<ThemeType>();

            int currentIndex = Array.IndexOf(themes, _themeService.CurrentTheme);

            ThemeType nextTheme = themes[(currentIndex + 1) % themes.Length];

            _themeService.ApplyTheme(nextTheme);
        }

        private void OnPinToggleClick(object sender, RoutedEventArgs e)
        {
            Topmost = !Topmost;
            PinButtonText.Text = Topmost ? "PIN: ON" : "PIN: OFF";
        }

        private void OnWindowIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            _systemMonitorService.SetFastMode(IsVisible && ActiveModule == DeckModuleType.SystemMonitor);
        }

        private void OnCloseButtonClick(object sender, RoutedEventArgs e)
        {
            _systemMonitorService.SetFastMode(false);
            Hide();
        }
    }
}