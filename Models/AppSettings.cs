using DECK.Constants;

namespace DECK.Models
{
    public sealed class AppSettings
    {   
        // Profile and AI
        public string UserName { get; set; } = string.Empty;
        public AiTone AiTone { get; set; } 
        public string OllamaBaseUrl { get; set; } = AppConstants.Settings.DefaultOllamaBaseUrl;
        public string ModelName { get; set; } = string.Empty;

        // UI and Sound
        public ThemeType CurrentTheme { get; set; } = ThemeType.MidnightLavender;
        public double WindowOpacity { get; set; } = AppConstants.Settings.DefaultOpacity;
        public bool EnableMechanicalSound { get; set; }
        public string GlobalHotkey { get; set; } = AppConstants.Settings.DefaultHotkey;

        //System and Alert
        public bool AutoStartWithWindows { get; set; }
        public int CpuAlertThresholdPercent { get; set; } = AppConstants.Settings.DefaultCpuAlertPercent;
        public int RamAlertThresholdPercent { get; set; } = AppConstants.Settings.DefaultRamAlertPercent;
        public int SustainedAlertSecond { get; set; } = AppConstants.Settings.SustainedAlertSecond;
        public List<string> IgnoredAlertProcesses { get; set; } = new();

        // Data
        public int MaxClipboardItems { get; set; } = AppConstants.Settings.DefaultClipboardLimit;
        public string CargoTempDirectory { get; set; } = string.Empty;        
    }
}