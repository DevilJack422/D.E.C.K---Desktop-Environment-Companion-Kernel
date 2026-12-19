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
            public const int ThemeDictionaryIndex = 0;
        }

        public static class Island
        {
            public const double CompactWidthPx = 260.0;
            public const double ExpandedWidthPx = 400.0;
            public const double HeightPx = 40.0;
            public const double TopMarginPx = 8.0;
            public const int NotifyExpandDurationMs = 2000;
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
    }
}