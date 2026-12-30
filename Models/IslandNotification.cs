namespace DECK.Models
{
    public sealed record IslandNotification(
        IslandPriority Priority,
        PixelExpression Expression,
        string Title,
        string Subtitle,
        bool AutoRevertToIdle = true
    );
}