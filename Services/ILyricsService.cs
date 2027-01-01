using DECK.Models;

namespace DECK.Services
{
    public interface ILyricsService : IDisposable
    {
        public Task<LyricsResult> GetLyricsAsync(string title, string artist, CancellationToken cancellationToken = default);
    }
}