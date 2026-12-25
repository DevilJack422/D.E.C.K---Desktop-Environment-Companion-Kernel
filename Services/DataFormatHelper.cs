using DECK.Constants;

namespace DECK.Services
{
    public static class DataFormatHelper
    {
        public static string FormatBytes(long bytes)
        {
            if (bytes < 0)
                bytes = 0;
            
            if (bytes >= AppConstants.SystemMonitor.BytesPerGb)
                return $"{bytes / AppConstants.SystemMonitor.BytesPerGb:F1} GB";
            
            if (bytes >= AppConstants.SystemMonitor.BytesPerMb)
                return $"{bytes / AppConstants.SystemMonitor.BytesPerMb:F0} MB";

            return $"{bytes / AppConstants.SystemMonitor.BytesPerKb:F0} KB";
        }

        public static string FormatSpeed(double bytesPerSec)
        {
            if (bytesPerSec <= 0)
                return "0 KB/S";

            if (bytesPerSec >= AppConstants.SystemMonitor.BytesPerMb)
                return $"{bytesPerSec / AppConstants.SystemMonitor.BytesPerMb:F2} MB/S";

            return $"{bytesPerSec / AppConstants.SystemMonitor.BytesPerKb:F0} KB/S";
        }

        public static double SnapToLedSegments(double normalizedRatio)
        {
            double clamped = System.Math.Clamp(normalizedRatio, 0.0, 1.0);

            if (clamped <= 0.0) return 0.0;

            int litSegment = (int)System.Math.Round(clamped * AppConstants.SystemMonitor.LedSegmentCount);
            if (litSegment == 0) litSegment = 1;

            return (double)litSegment / AppConstants.SystemMonitor.LedSegmentCount;
        }
    }
}