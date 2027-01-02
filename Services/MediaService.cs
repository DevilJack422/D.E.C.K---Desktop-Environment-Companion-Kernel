using System.Windows.Media.Imaging;
using DECK.Constants;
using DECK.Models;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace DECK.Services
{
    public sealed class MediaService : DisposableServiceBase, IMediaService
    {
        private readonly record struct TrackMetadata(
            string Title,
            string Artist,
            string AppId,
            BitmapSource? AlbumArt
        );

        private GlobalSystemMediaTransportControlsSessionManager? _sessionManager;
        private CancellationTokenSource? _cts;
        private volatile bool _fastMode = false;
        private string _cachedTrackKey = string.Empty;
        private BitmapSource? _cachedAlbumArt;
        private bool _thumbnailAttempted;

        private static readonly TimeSpan MaxTimelineInterpolationHours = TimeSpan.FromHours(4.0);
        private static readonly MediaSessionSnapShot CreateEmptySnapshot = new(
            false, 
            false, 
            AppConstants.Music.NoMediaTitle, 
            AppConstants.Music.NoMediaArtist, 
            string.Empty, 
            TimeSpan.Zero, 
            TimeSpan.Zero, 
            null
        );

        private const string UnknowArtistFallback = "UNKNOWN ARTIST";

        public MediaSessionSnapShot LatestMedia { get; private set; } = CreateEmptySnapshot;
        
        public event EventHandler<MediaSessionSnapShot>? MediaUpdated;

        public void Start()
        {
            if (_cts is not null) return;

            _cts = new CancellationTokenSource();
            _ = Task.Run(() => MediaPollLoopAsync(_cts.Token));
        }

        public void SetFastMode(bool enabled) => _fastMode = enabled;

        public async Task TogglePlayPauseAsync()
        {
            var session = _sessionManager?.GetCurrentSession();
            if (session is null) return;

            try
            {
                await session.TryTogglePlayPauseAsync();
            }
            catch
            {
                return;
            }
        }

        public async Task SkipNextAsync()
        {
            var session = _sessionManager?.GetCurrentSession();
            if (session is null) return;

            try
            {
                await session.TrySkipNextAsync();
            }
            catch
            {
                return;
            }
        }

        public async Task SkipPreviousAsync()
        {
            var session = _sessionManager?.GetCurrentSession();
            if (session is null) return;

            try
            {
                await session.TrySkipPreviousAsync();
            }
            catch
            {
                return;
            }
        }

        public async Task SeekAsync(TimeSpan position)
        {
            var session = _sessionManager?.GetCurrentSession();
            if (session is null) return;

            try
            {
                await session.TryChangePlaybackPositionAsync(Math.Max(0L, position.Ticks));
            }
            catch
            {
                return;
            }
        }

        protected override void OnDisposeManaged()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            _cachedAlbumArt = null;

            base.OnDisposeManaged();
        }

        private async Task MediaPollLoopAsync(CancellationToken token)
        {
            try
            {
                _sessionManager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

                while (!token.IsCancellationRequested)
                {
                    MediaSessionSnapShot snap = await SampleSessionAsync();
                    LatestMedia = snap;
                    MediaUpdated?.Invoke(this, snap);

                    int delayMs = _fastMode 
                        ? AppConstants.Music.FastTimelinePollMs 
                        : AppConstants.Music.BackgroundPollMs;

                    try
                    {
                        await Task.Delay(delayMs, token);
                    }
                    catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
                    {
                        break;
                    }
                }
            }
            catch
            {
                return; 
            }
        }

        private async Task<MediaSessionSnapShot> SampleSessionAsync()
        {
            try
            {
                var session = await GetActiveSessionAsync();
                if (session is null)
                {
                    ClearTrackCache();
                    return CreateEmptySnapshot;
                }

                bool isPlaying = IsSessionPlaying(session);
                TrackMetadata track = await ReadTrackMetadataAsync(session);
                (TimeSpan position, TimeSpan duration) = ReadTimeline(session.GetTimelineProperties(), isPlaying);

                return new MediaSessionSnapShot(
                    HasSession: true,
                    IsPlaying: isPlaying,
                    Title: track.Title,
                    Artist: track.Artist,
                    SourceAppId: track.AppId,
                    Position: position,
                    Duration: duration,
                    AlbumArt: track.AlbumArt
                );
            }
            catch (Exception)
            {
                return CreateEmptySnapshot;
            }
        }

        private static async Task<BitmapSource?> DecodeThumbnailAsync(IRandomAccessStreamReference? thumbRef)
        {
            if (thumbRef is null) return null;

            try
            {
                using var winRtStream = await thumbRef.OpenReadAsync();
                using Stream netStream = winRtStream.AsStreamForRead();
                using var mem = new MemoryStream();

                await netStream.CopyToAsync(mem);

                if (mem.Length == 0) return null;

                mem.Position = 0;

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = AppConstants.Music.ThumbnailDecodeWidthPx;
                bmp.StreamSource = mem;
                bmp.EndInit();
                bmp.Freeze();

                return bmp;
            }
            catch
            {
                return null;
            }
        }

        private async Task<GlobalSystemMediaTransportControlsSession?> GetActiveSessionAsync()
        {
            _sessionManager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            return _sessionManager?.GetCurrentSession();
        }

        private static bool IsSessionPlaying(GlobalSystemMediaTransportControlsSession session)
            => session.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

        private async Task<TrackMetadata> ReadTrackMetadataAsync(GlobalSystemMediaTransportControlsSession session)
        {
            var props = await session.TryGetMediaPropertiesAsync();

            string title = NormalizeText(props?.Title, AppConstants.Music.NoMediaTitle);
            string artist = NormalizeText(props?.Artist, UnknowArtistFallback); 
            string appId = session.SourceAppUserModelId ?? string.Empty;

            BitmapSource? albumArt = await GetOrUpdateAlbumArtAsync(appId, title, artist, props?.Thumbnail);
            
            return new TrackMetadata(title, artist, appId, albumArt);
        }

        private async Task<BitmapSource?> GetOrUpdateAlbumArtAsync(string appId, string title, string artist, IRandomAccessStreamReference? thumbnail)
        {
            string trackKey = $"{appId}|{title}|{artist}";
            if (!string.Equals(trackKey, _cachedTrackKey, StringComparison.OrdinalIgnoreCase))
            {
                _cachedTrackKey = trackKey;
                _cachedAlbumArt = null;
                _thumbnailAttempted = false;
            }

            if (!_thumbnailAttempted && thumbnail is not null)
            {
                _thumbnailAttempted = true;
                _cachedAlbumArt = await DecodeThumbnailAsync(thumbnail);
            }

            return _cachedAlbumArt;
        }

        private static (TimeSpan Position, TimeSpan Duration) ReadTimeline(GlobalSystemMediaTransportControlsSessionTimelineProperties? timeline, bool isPlaying)
        {
            if (timeline is null)
                return (TimeSpan.Zero, TimeSpan.Zero);

            TimeSpan duration = timeline.EndTime > TimeSpan.Zero ? timeline.EndTime : TimeSpan.Zero;
            TimeSpan position = timeline.Position;

            if (isPlaying && timeline.LastUpdatedTime != default)
            {
                TimeSpan elapsed = DateTimeOffset.UtcNow - timeline.LastUpdatedTime;
                if (elapsed > TimeSpan.Zero && elapsed < MaxTimelineInterpolationHours)
                    position += elapsed;
            }

            TimeSpan maxPosition = duration > TimeSpan.Zero ? duration : TimeSpan.MaxValue;
            position = TimeSpan.FromTicks(Math.Clamp(position.Ticks, 0L, maxPosition.Ticks));

            return (position, duration);
        }

        private void ClearTrackCache()
        {
            _cachedTrackKey = string.Empty;
            _cachedAlbumArt = null;
            _thumbnailAttempted = false;
        }

        private static string NormalizeText(string? value, string fallback)
            => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}