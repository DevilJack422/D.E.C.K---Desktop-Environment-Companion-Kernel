using DECK.Models;

namespace DECK.Services
{
    public interface IMediaService : IDisposable
    {
        public MediaSessionSnapShot LatestMedia { get; }
        public event EventHandler<MediaSessionSnapShot>? MediaUpdated;
        
        public void Start();
        public void SetFastMode(bool enabled);
        public Task TogglePlayPauseAsync();
        public Task SkipNextAsync();
        public Task SkipPreviousAsync();
        public Task SeekAsync(TimeSpan position);
    }
}