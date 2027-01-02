namespace DECK.Constants
{
    public static class AppConstants
    {
        public static class Themes
        {
            public const string MidnightLavenderUri = "pack://application:,,,/Resources/Themes/MidnightLavender.xaml";
            public const string CyberMintUri = "pack://application:,,,/Resources/Themes/CyberMint.xaml";
            public const string SolarAmberUri = "pack://application:,,,/Resources/Themes/SolarAmber.xaml";
            public const string AccentPrimaryBrushKey = "AccentPrimaryBrush";
            public const string StatusWarningBrushKey = "StatusWarningBrush";
            public const string StatusErrorBrushKey = "StatusErrorBrush";
            public const string TactileButtonStyleKey = "TactileButtonStyle";
            public const string TactileButtonActiveStyleKey = "TactileButtonActiveStyle";
            public const int ThemeDictionaryIndex = 0;
        }

        public static class Island
        {
            public const double CompactWidthPx = 300.0;
            public const double MusicWidthPx = 350.0;
            public const double ExpandedWidthPx = 460.0;
            public const double HeightPx = 40.0;
            public const double TopMarginPx = 8.0;
            public const double MarqueeStepPx = 1.1;
            public const int AnimIntervalMs = 40;
            public const int MarqueeStartPauseTicks= 38;
            public const int MarqueeEndPauseTicks = 18;
            public const int NotifyExpandDurationMs = 5000;
            public const int AlertExpandDurationMs = 7500;
            public const string DefaultIdleTitle = "DECK // STANDBY";
            public const string DefaultIdleSubtitle = "ALT+SPACE TO OPEN DECK";
        }

        public static class PixelFace
        {
            public const double CanvasSizePx = 32.0;
            public const double EyeWidthPx = 5.0;
            public const double EyeHeightPx = 12.0;
            public const double LeftEyeBaseX = 8.0;
            public const double RightEyeBaseX = 19.0;
            public const double EyeBaseY = 10.0;
            public const double MaxLookOffsetPx = 3.0;
            public const double LookInertiaFactor = 0.22;
            public const double FrownAngleDeg = 16.0;
            public const double SleepScaleY = 0.25;
            public const double SleepOpacity = 0.45;
            public const int LookTrackingIntervalMs = 33;
            public const int BlinkIntervalMs = 4200;
            public const int BlinkCloseDurationMs = 110; 
        }

        public static class HotKey
        {
            public const string ToggleDeckName = "DECK_ToggleControlDeck";
        }

        public static class Paths
        {
            public const string AppSettingsFileName = "appsettings.json";
            public const string DataDirectoryName = "Data";
            public const string QuickLaunchFileName = "quickLaunch.json";
            public const string DefaultCargoTempDir = "Data/CargoTemp";
            public const string WindowsRunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
            public const string RegistryAppName = "DECK";
        }

        public static class SettingsDefaults
        {
            public const string SectionName = "DeckSettings";
            public const string DefaultUserName = "Commander";
            public const string DefaultAiTone = "Concise, technical, helpful";
            public const string DefaultOllamaUrl = "http://localhost:11434";
            public const string DefaultHotkey = "Alt+Space";
            public const double MinOpacity = 0.50;
            public const double MaxOpacity = 1.00;
            public const double DefaultOpacity = 0.90;
            public const int MinAlertPercent = 50;
            public const int MaxAlertPercent = 100;
            public const int DefaultCpuAlertPercent = 90;
            public const int DefaultRamAlertPercent = 85;
            public const int MinSustainedSeconds = 3;
            public const int MaxSustainedSeconds = 120;
            public const int DefaultSustainedSeconds = 10;
            public const int MinClipboardItems = 5;
            public const int MaxClipboardItems = 200;
            public const int DefaultClipboardItems = 30;
        }

        public static class DeckWindow
        {
            public const double DefaultWidthPx = 920.0;
            public const double DefaultHeightPx = 600.0;
            public const double TopOffsetFromIslandPx = 58.0;
        }

        public static class Ollama
        {
            public const string TagsEndpointPath = "/api/tags";
            public const int TagsTimeoutSeconds = 4;
        }

        public static class SystemMonitor
        {
            public const double BytesPerKb = 1024.0;
            public const double BytesPerMb = 1024.0 * 1024.0;
            public const double BytesPerGb = 1024.0 * 1024.0 * 1024.0;
            public const double WarningLevelPercent = 75.0;
            public const double NetBarScaleMaxBytesPerSec = 10.0 * 1024.0 * 1024.0;
            public const int FastPollIntervalMs = 1000;
            public const int BackgroundPollIntervalMs = 3000;
            public const int ProcessScanIntervalMs = 3000;
            public const int StorageRefreshTicks = 10;
            public const int GpuCounterRefreshTicks = 15;
            public const int LedSegmentCount = 20;
            public const int TopProcessCount = 5;
            public const int AlertCooldownSeconds = 60;
        }

        public static class Music
        {
            public const int FastTimelinePollMs = 250;
            public const int BackgroundPollMs = 1500;
            public const int ThumbnailDecodeWidthPx = 180;
            public const int VinylSpinIntervalMs = 33;
            public const int LyricsHttpTimeoutSecond = 6;
            public const double VinylDegreesPerTick = 1.8;
            public const string LyricsApiBaseUrl = "https://lrclib.net/api/get";
            public const string LyricsSearchApiUrl = "https://lrclib.net/api/search";
            public const string LyricsUserAgent = "DECK-Companion/2.0";
            public const string LyricsNotFoundOrOfflineMessage = "Lyrics not found, please re-connect internet!";
            public const string NoMediaTitle = "NO ACTIVE MEDIA";
            public const string NoMediaArtist = "WAITING FOR WINDOWS SMTC...";
        }
    }
}