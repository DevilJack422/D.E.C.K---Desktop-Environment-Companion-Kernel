namespace DECK.Models
{
    public enum ThemeType
    {
        MidnightLavender,
        CyberMint,
        SolarAmber
    }

    public enum FaceState
    {
        Idle,
        Music,
        Thinking,
        Warning,
        Error,
        Sleep
    }

    public enum AiTone
    {
        Concise,
        Friendly,
        Technical
    }

    public enum IslandPriorityLevel
    {
        Idle = 0,
        Music = 1,
        AiStreaming = 2,
        Alert = 3
    }
}
