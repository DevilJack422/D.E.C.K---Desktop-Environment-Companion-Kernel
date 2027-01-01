using System.Windows.Media.Imaging;

namespace DECK.Models
{
    public sealed record MediaSessionSnapShot(
        bool HasSession,
        bool IsPlaying,
        string Title,
        string Artist,
        string SourceAppId,
        TimeSpan Position,
        TimeSpan Duration,
        BitmapSource? AlbumArt
    );
}