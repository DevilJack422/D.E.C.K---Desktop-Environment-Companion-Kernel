namespace DECK.Constants
{
    public static class AppConstants
    {
        public static class Configurations
        {
            public const string AppSettingsFileName = "appsettings.json";
            public const string DataDirectoryName = "Data";
            public const string ThemePathFormat = "Resources/Themes/{0}.xaml";
            public const string DefaultThemeName = "MidnightLavender";
        }

        public static class Settings
        {
            public const string DefaultOllamaBaseUrl = "http://localhost:11434";
            public const string DefaultHotkey = "Alt+Space";
            public const double DefaultOpacity = 0.90;
            public const double MinOpacity = 0.50;
            public const double MaxOpacity = 1.00;
            public const int DefaultCpuAlertPercent = 85;
            public const int DefaultRamAlertPercent = 85;
            public const int SustainedAlertSecond = 10;
            public const int DefaultClipboardLimit = 30;
        }

        public static class DynamicIsland
        {
            public const int IslandTopMarginPx = 8;
            public const int IslandCollapsedWidthPx = 300;
            public const int IslandExpandedWidthPx = 380;
            public const int IslandNotifyDurationMs = 2000;
        }

        public static class PixelFace
        {
            public const int EyeTrackIntervalMs = 33;
            public const int EyeTrackIdleIntervalMs = 150;
            public const int BlinkIntervalMinMs = 2500;
            public const int BlinkIntervalMaxMs = 5500;
            public const int BlinkDurationMs = 140;
            public const double EyeMaxOffsetPx = 3.0;
            public const double EyeInertiaFactor = 0.25;
        }

        public static class ResourceKeys
        {
            public const string KeyAccentPrimaryBrush = "AccentPrimaryBrush";
            public const string KeyStatusWarningBrush = "StatusWarningBrush";
            public const string KeyStatusErrorBrush = "StatusErrorBrush";
            public const string KeyStatusOkBrush = "StatusOkBrush";
        }
    }
}