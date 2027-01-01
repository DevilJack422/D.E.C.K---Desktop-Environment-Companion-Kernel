namespace DECK.Models
{
    public sealed record LyricsResult(
        bool Found,
        bool IsSynced,
        IReadOnlyList<LyricLine> Lines,
        string StatusMessage
    );
}