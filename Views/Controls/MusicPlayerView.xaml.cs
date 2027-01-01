using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DECK.Constants;
using DECK.Models;
using DECK.Services;

namespace DECK.Views.Controls
{
    public partial class MusicPlayerView : UserControl
    {
        private IMediaService? _mediaService;
        private ILyricsService? _lyricsService;
        private CancellationTokenSource? _lyricsCts;
        private IReadOnlyList<LyricLine> _currentLines = Array.Empty<LyricLine>();
        private bool _isCurrentLyricsSynced = false;
        private bool _isUserDraggingTimeline = false;
        private bool _isPlaying = false;
        private string _activeKey = string.Empty;
        private int _activeLyricIndex = -1;

        private readonly DispatcherTimer _vinylTimer = new();

        public MusicPlayerView()
        {
            InitializeComponent();

            _vinylTimer.Interval = TimeSpan.FromMilliseconds(AppConstants.Music.VinylSpinIntervalMs);
            _vinylTimer.Tick += OnVinylSpinTick;
        }

        public void Initialize(IMediaService mediaService, ILyricsService lyricsService)
        {
            _mediaService = mediaService;
            _lyricsService = lyricsService;

            _mediaService.MediaUpdated += OnMediaUpdated;

            RenderSnapshot(_mediaService.LatestMedia);
        }

        private async void OnPrevTrackClick(object sender, RoutedEventArgs e)
        {
            if (_mediaService is not null)
                await _mediaService.SkipPreviousAsync();
        }

        private async void OnPlayPauseClick(object sender, RoutedEventArgs e)
        {
            if (_mediaService is not null)
                await _mediaService.TogglePlayPauseAsync();
        }

        private async void OnNextTrackClick(object sender, RoutedEventArgs e)
        {
            if (_mediaService is not null)
                await _mediaService.SkipNextAsync();
        }

        private async void OnTimelineDragCompleted(object sender, MouseButtonEventArgs e)
        {
            _isUserDraggingTimeline = false;

            if (_mediaService is not null)
                await _mediaService.SeekAsync(TimeSpan.FromSeconds(TimelineSlider.Value));
        }

        private void OnTimelineDragStarted(object sender, MouseButtonEventArgs e) =>
            _isUserDraggingTimeline = true;

        private void OnRetryLyricsClick(object sender, RoutedEventArgs e)
        {
            if (_mediaService is not null)
            {
                var s = _mediaService.LatestMedia;
                _ = LoadLyricsForCurrentTrackAsync(s.HasSession, s.Title, s.Artist);
            }
        }

        private void OnControlIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible && _isPlaying)
                _vinylTimer.Start();
            else
                _vinylTimer.Stop();
        }

        private void OnVinylSpinTick(object? sender, EventArgs e)
        {
            if (!IsVisible || !_isPlaying)
            {
                _vinylTimer.Stop();
                return;
            }

            VinylRotateTransform.Angle = (VinylRotateTransform.Angle + AppConstants.Music.VinylDegreesPerTick) % 360.0;
        }

        private void OnMediaUpdated(object? sender, MediaSessionSnapShot snapShot) =>
            Dispatcher.InvokeAsync(() => RenderSnapshot(snapShot));

        private void RenderSnapshot(MediaSessionSnapShot snapShot)
        {
            _isPlaying = snapShot.HasSession && snapShot.IsPlaying;

            // Control timer routate the disc
            if (_isPlaying && IsVisible)
            {
                if (!_vinylTimer.IsEnabled)
                    _vinylTimer.Start();
            }
            else
                _vinylTimer.Stop();

            // Update media text
            TrackTitleText.Text = snapShot.Title;
            ArtistNameText.Text = snapShot.Artist;
            PlayPauseButtonText.Text = snapShot.IsPlaying ? "❚❚" : "▶";
            SourceBadgeText.Text = snapShot.HasSession
                ? (snapShot.IsPlaying ? "SMTC // PLAYING" : "SMTC // PAUSE")
                : "SMTC // IDLE";

            // Album art on Vinyl disc
            if (snapShot.AlbumArt is not null)
            {
                AlbumArtImageBrush.ImageSource = snapShot.AlbumArt;
                AlbumArtEllipse.Visibility = Visibility.Visible;
                DefaultCenterLabel.Visibility = Visibility.Collapsed;
            }
            else
            {
                AlbumArtEllipse.Visibility = Visibility.Collapsed;
                DefaultCenterLabel.Visibility = Visibility.Visible;
            }

            // Progress bar
            if (!_isUserDraggingTimeline)
            {
                double totalSec = Math.Max(1.0, snapShot.Duration.TotalSeconds);

                TimelineSlider.Maximum = totalSec;
                TimelineSlider.Value = Math.Clamp(snapShot.Position.TotalSeconds, 0.0, totalSec);

                CurrentTimeText.Text = FormatMnSs(snapShot.Position);
                TotalTimeText.Text = FormatMnSs(snapShot.Duration);
            }

            string newKey = snapShot.HasSession ? $"{snapShot.Title}|{snapShot.Artist}" : string.Empty;
            if (!string.Equals(newKey, _activeKey, StringComparison.OrdinalIgnoreCase))
            {
                _activeKey = newKey;
                _ = LoadLyricsForCurrentTrackAsync(snapShot.HasSession, snapShot.Title, snapShot.Artist);
            }

            if (_isCurrentLyricsSynced && _currentLines.Count > 0)
                SyncActiveLyricLine(snapShot.Position);
        }

        private async Task LoadLyricsForCurrentTrackAsync(bool hasSession, string title, string artist)
        {
            _lyricsCts?.Cancel();
            _lyricsCts?.Dispose();
            _lyricsCts = new CancellationTokenSource();
            _isCurrentLyricsSynced = false;

            CancellationToken token = _lyricsCts.Token;

            _currentLines = Array.Empty<LyricLine>();
            _activeLyricIndex = -1;

            LyricsListBox.ItemsSource = null;

            if (!hasSession || _lyricsService is null)
            {
                SetLyricsStatus(Visibility.Visible, AppConstants.Music.NoMediaArtist, "STANDBY");
                return;
            }

            SetLyricsStatus(Visibility.Visible, "SEARCHING SYNCED .LRC...", "FETCHING");

            LyricsResult result = await _lyricsService.GetLyricsAsync(title, artist, token);

            if (token.IsCancellationRequested) return;

            if (result.Found && result.Lines.Count > 0)
            {
                _currentLines = result.Lines;
                _isCurrentLyricsSynced = result.IsSynced;

                LyricsListBox.ItemsSource = _currentLines;
                LyricsFallbackOverlay.Visibility = Visibility.Collapsed;
                LyricsStatusBadgeText.Text = result.StatusMessage;
                
                return;
            }

            SetLyricsStatus(Visibility.Visible,
                AppConstants.Music.LyricsNotFoundOrOfflineMessage,
                "OFFLINE / NO LRC");
        }

        private void SyncActiveLyricLine(TimeSpan currentPosition)
        {
            int index = -1;
            for (int i = 0; i < _currentLines.Count; i++)
            {
                if (_currentLines[i].TimeStamp <= currentPosition)
                    index = i;
                else break;
            }

            if (index == _activeLyricIndex) return;

            if (_activeLyricIndex >= 0 && _activeLyricIndex < _currentLines.Count)
                _currentLines[_activeLyricIndex].IsActive = false;

            _activeLyricIndex = index;
            if (_activeLyricIndex >= 0)
            {
                _currentLines[_activeLyricIndex].IsActive = true;

                if (IsVisible)
                    LyricsListBox.ScrollIntoView(_currentLines[_activeLyricIndex]);
            }
        }

        private static string FormatMnSs(TimeSpan time)
        {
            if (time < TimeSpan.Zero)
                time = TimeSpan.Zero;

            return $"{(int)time.TotalMinutes:D2}:{time.Seconds:D2}";
        }

        private void SetLyricsStatus(Visibility visibility, string fallbackText, string badgeText)
        {
            LyricsFallbackOverlay.Visibility = visibility;
            LyricsFallbackText.Text = fallbackText;
            LyricsStatusBadgeText.Text = badgeText;
        }
    }
}