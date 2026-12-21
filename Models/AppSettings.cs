using DECK.Constants;

namespace DECK.Models
{
    public sealed class AppSettings
    {
        public string UserName { get; set; } = AppConstants.SettingsDefaults.DefaultUserName;
        public string AiTone { get; set; } = AppConstants.SettingsDefaults.DefaultAiTone;
        public OllamaSettings Ollama { get; set; } = new();
        public AppearanceSettings Appearance { get; set; } = new();
        public SystemSettings System { get; set; } = new();
        public ClipboardSettings Clipboard { get; set; } = new();
        public CargoBaySettings CargoBay { get; set; } = new();
    }

    public sealed class OllamaSettings
    {
        public string BaseUrl { get; set; } = AppConstants.SettingsDefaults.DefaultOllamaUrl;
        public string ModelName { get; set; } = string.Empty;
    }

    public sealed class AppearanceSettings
    {
        public ThemeType CurrentTheme { get; set; } = ThemeType.MidnightLavender;
        public double WindowOpacity { get; set; } = AppConstants.SettingsDefaults.DefaultOpacity;
        public bool EnableMechanicalSounds { get; set; } = true;
    }

    public sealed class SystemSettings
    {
        public string Hotkey { get; set; } = AppConstants.SettingsDefaults.DefaultHotkey;
        public bool AutoStartWithWindows { get; set; } = false;
        public int CpuAlertThresholdPercent { get; set; } = AppConstants.SettingsDefaults.DefaultCpuAlertPercent;
        public int RamAlertThresholdPercent { get; set; } = AppConstants.SettingsDefaults.DefaultRamAlertPercent;
        public int SustainedAlertSeconds { get; set; } = AppConstants.SettingsDefaults.DefaultSustainedSeconds;
        public List<string> AlertExemptApps { get; set; } = new() { "devenv", "rider64" };
    }

    public sealed class ClipboardSettings
    {
        public int MaxItems { get; set; } = AppConstants.SettingsDefaults.DefaultClipboardItems;
    }

    public sealed class CargoBaySettings
    {
        public string TempZipDirectory { get; set; } = AppConstants.Paths.DefaultCargoTempDir;
    }
}