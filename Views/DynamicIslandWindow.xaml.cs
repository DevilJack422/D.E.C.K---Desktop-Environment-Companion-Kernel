using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DECK.Constants;
using DECK.Models;

namespace DECK.Views
{
    public partial class DynamicIslandWindow : Window
    {
        private readonly DispatcherTimer _revertTimer = new();
        private readonly DispatcherTimer _ambientAnimTimer = new();

        private IslandPriority _currentPriority = IslandPriority.Idle;
        private bool _isAmbientMusicPlaying = false;
        private bool _marqueeAtEnd = false;
        private string _ambientMusicTitle = string.Empty;
        private string _ambientMusicSubtitle = string.Empty;
        private int _marqueePauseTickRemaining = AppConstants.Island.MarqueeStartPauseTicks;
        private double _eqPhase;

        private const double MinOverflowToScrollPx = 2.0;
        private const double EqMinHeightPx = 2.5;
        private const double EqAmplitudePx = 8.5;
        private const double EqPhaseStep = 0.32;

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
            
            ResetMarquee();
            AudioVisualizerPanel.Visibility = Visibility.Collapsed;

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

            ApplyAmbientOrIdleState();
        }

        public void ApplyOpacity(double opacity)
        {
            IslandShell.Opacity = Math.Clamp(
                opacity, 
                AppConstants.SettingsDefaults.MinOpacity,
                AppConstants.SettingsDefaults.MaxOpacity);
        }

        public void UpdateAmbientMusic(bool isPlaying, string title, string artist)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.InvokeAsync(() => UpdateAmbientMusic(isPlaying, title, artist));
                return;
            }

            string newTitle = $"♫ {title}";
            string newSubtitle = artist;

            if (_isAmbientMusicPlaying == isPlaying
                && _ambientMusicTitle == newTitle
                && _ambientMusicSubtitle == newSubtitle)
                return;

            bool trackedChanged = _ambientMusicTitle != newTitle;
            _isAmbientMusicPlaying = isPlaying;
            _ambientMusicTitle = newTitle;
            _ambientMusicSubtitle = newSubtitle;

            if (trackedChanged)
                ResetMarquee();

            if (_currentPriority <= IslandPriority.Music)
                ApplyAmbientOrIdleState();
        }
        
        private void ApplyAmbientOrIdleState()
        {
            if (_isAmbientMusicPlaying)
            {
                IslandShell.Width = AppConstants.Island.MusicWidthPx;
                _currentPriority = IslandPriority.Music;
                IslandPrimaryText.Text = _ambientMusicTitle;
                IslandSecondaryText.Text = _ambientMusicSubtitle;
                AudioVisualizerPanel.Visibility = Visibility.Visible;
                PixelFace.SetExpression(PixelExpression.Music);

                if (!_ambientAnimTimer.IsEnabled)
                    _ambientAnimTimer.Start();
            }
            else
            {
                _ambientAnimTimer.Stop();
                ResetMarquee();
                AudioVisualizerPanel.Visibility = Visibility.Collapsed;

                IslandShell.Width = AppConstants.Island.CompactWidthPx;
                _currentPriority = IslandPriority.Idle;
                IslandPrimaryText.Text = AppConstants.Island.DefaultIdleTitle;
                IslandSecondaryText.Text = AppConstants.Island.DefaultIdleSubtitle;
                PixelFace.SetExpression(PixelExpression.Idle);
            }

            PositionAtTopCenter();
        }

        private void ResetMarquee()
        {
            PrimaryTextTranslate.X = 0;
            _marqueeAtEnd = false;
            _marqueePauseTickRemaining = AppConstants.Island.MarqueeStartPauseTicks;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            PositionAtTopCenter();

            _revertTimer.Interval = TimeSpan.FromMilliseconds(AppConstants.Island.NotifyExpandDurationMs);
            _revertTimer.Tick -= OnRevertTimerTick;
            _revertTimer.Tick += OnRevertTimerTick;

            _ambientAnimTimer.Interval = TimeSpan.FromMilliseconds(AppConstants.Island.AnimIntervalMs);
            _ambientAnimTimer.Tick -= OnAmbientAnimTick;
            _ambientAnimTimer.Tick += OnAmbientAnimTick;
        }

        private void OnWindowClosing(object? sender, CancelEventArgs e)
        {
            _revertTimer.Stop();
            TrayIcon.Dispose();

            _ambientAnimTimer.Stop();
            _ambientAnimTimer.Tick -= OnAmbientAnimTick;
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

        private void OnAmbientAnimTick(object? sender, EventArgs e)
        {
            if (!_isAmbientMusicPlaying || _currentPriority != IslandPriority.Music)
            {
                _ambientAnimTimer.Stop();
                return;
            }

            _eqPhase += EqPhaseStep;
            EqBar1.Height = ComputeEqBarHeigh(0);
            EqBar2.Height = ComputeEqBarHeigh(1);
            EqBar3.Height = ComputeEqBarHeigh(2);
            EqBar4.Height = ComputeEqBarHeigh(3);
            EqBar5.Height = ComputeEqBarHeigh(4);

            double overflow = IslandPrimaryText.ActualWidth - PrimaryTextViewport.ActualWidth;
            if (overflow <= MinOverflowToScrollPx)
            {
                PrimaryTextTranslate.X = 0;
                return;
            }

            if (_marqueePauseTickRemaining > 0)
            {
                _marqueePauseTickRemaining--;
                if (_marqueePauseTickRemaining == 0 && _marqueeAtEnd)
                {
                    PrimaryTextTranslate.X = 0;
                    _marqueeAtEnd = false;
                    _marqueePauseTickRemaining = AppConstants.Island.MarqueeStartPauseTicks;
                }

                return;
            }

            double nextX = PrimaryTextTranslate.X - AppConstants.Island.MarqueeStepPx;
            if (nextX <= -overflow)
            {
                PrimaryTextTranslate.X = -overflow;
                _marqueeAtEnd = true;
                _marqueePauseTickRemaining = AppConstants.Island.MarqueeEndPauseTicks;
            }
            else
            {
                PrimaryTextTranslate.X = nextX;
            }
        }

        private static readonly (double Frequency, double PhraseOffset)[] EqWaveConfigs =
        {
            (1.1, 0.0),
            (1.7, 0.8),
            (1.3, 1.9),
            (2.1, 2.7),
            (1.5, 3.6)
        };

        private double ComputeEqBarHeigh(int barIndex)
        {
            (double freq, double offset) = EqWaveConfigs[barIndex];
            return EqMinHeightPx + EqAmplitudePx * Math.Abs(Math.Sin(_eqPhase * freq + offset));
        }
    }
}