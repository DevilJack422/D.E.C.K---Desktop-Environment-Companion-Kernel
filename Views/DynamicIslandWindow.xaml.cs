using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using DECK.Constants;
using DECK.Models;

namespace DECK.Views
{
    public partial class DynamicIslandWindow : Window
    {
        private readonly DispatcherTimer _revertTimer = new();

        private IslandPriority _currentPriority = IslandPriority.Idle;

        public event EventHandler? ExpandRequested;

        public DynamicIslandWindow()
        {
            InitializeComponent();
        }

        public void PositionAtTopCenter()
        {
            Rect workArea = SystemParameters.WorkArea;

            double islandWidth = !double.IsNaN(IslandShell.Width) && IslandShell.Width > 0 
                ? IslandShell.Width
                : (ActualWidth > 0 ? ActualWidth : AppConstants.Island.CompactWidthPx);
            
            Left = workArea.Left + (workArea.Width - islandWidth) / 2.0;
            Top = workArea.Top + AppConstants.Island.TopMarginPx;
        }

        public void ShowNotification(IslandNotification notification)
        {
            if (notification is null) return;

            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => ShowNotification(notification));
                return;
            }

            if (notification.Priority < _currentPriority && _currentPriority != IslandPriority.Idle)
                return;

            IslandPrimaryText.Text = notification.Title;
            IslandSecondaryText.Text = notification.Subtitle;

            PixelFace.SetExpression(notification.Expression);

            IslandShell.Width = AppConstants.Island.ExpandedWidthPx;
            PositionAtTopCenter();

            _revertTimer.Stop();
            if (notification.AutoRevertToIdle)
            {
                int durationMs = notification.Priority >= IslandPriority.Alert
                    ? AppConstants.Island.AlertExpandDurationMs
                    : AppConstants.Island.NotifyExpandDurationMs;

                _revertTimer.Interval = TimeSpan.FromMilliseconds(durationMs);
                _revertTimer.Start();
            }

            _currentPriority = notification.Priority;
        }

        public void OnRevertTimerTick(object? sender, EventArgs e)
        {
            if (IslandShell.IsMouseOver) return;
            
            _revertTimer.Stop();

            IslandShell.Width = AppConstants.Island.CompactWidthPx;

            _currentPriority = IslandPriority.Idle;
            IslandPrimaryText.Text = AppConstants.Island.DefaultIdleTitle;
            IslandSecondaryText.Text = AppConstants.Island.DefaultIdleSubtitle;

            PixelFace.SetExpression(PixelExpression.Idle);

            PositionAtTopCenter();
        }

        public void ApplyOpacity(double opacity)
        {
            IslandShell.Opacity = Math.Clamp(
                opacity, 
                AppConstants.SettingsDefaults.MinOpacity,
                AppConstants.SettingsDefaults.MaxOpacity);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            PositionAtTopCenter();
            _revertTimer.Interval = TimeSpan.FromMilliseconds(AppConstants.Island.NotifyExpandDurationMs);
            _revertTimer.Tick -= OnRevertTimerTick;
            _revertTimer.Tick += OnRevertTimerTick;
        }

        private void OnWindowClosing(object? sender, CancelEventArgs e)
        {
            _revertTimer.Stop();
            TrayIcon.Dispose();
        }

        private void OnExpandButtonClick(object sender, RoutedEventArgs e)
        {
            ExpandRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnTrayOpenDeckClick(object sender, RoutedEventArgs e)
        {
            ExpandRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnTrayExitClick(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}