using System.Windows;
using System.Windows.Controls;
using DECK.Constants;
using DECK.Models;
using DECK.Services;
using Microsoft.Win32;

namespace DECK.Views.Controls
{
    public partial class SettingsView : UserControl
    {
        private ISettingsService? _settingsService;
        private IThemeService? _themeService;
        private ThemeType _selectedTheme = ThemeType.MidnightLavender;

        public SettingsView()
        {
            InitializeComponent();
        }

        public void Initialize(ISettingsService settingsService, IThemeService themeService)
        {
            _settingsService = settingsService;
            _themeService = themeService;

            LoadFromSettings(_settingsService.CurrentSettings);
        }

        private void LoadFromSettings(AppSettings settings)
        {
            UserNameBox.Text = settings.UserName;

            AiToneBox.Text = settings.AiTone;
            OllamaUrlBox.Text = settings.Ollama.BaseUrl;
            OllamaModelBox.Text = settings.Ollama.ModelName;

            _selectedTheme = settings.Appearance.CurrentTheme;
            ActiveThemeText.Text = $"ACTIVE: {_selectedTheme.ToString().ToUpperInvariant()}";
            TactileUiHelper.HighlightButtonByTag(ThemeButtonsPanel, _selectedTheme.ToString());

            OpacitySlider.Value = settings.Appearance.WindowOpacity;
            OpacityValueText.Text = $"{(int)Math.Round(settings.Appearance.WindowOpacity * 100)}%";

            MechSoundCheck.IsChecked = settings.Appearance.EnableMechanicalSounds;

            HotkeyBox.Text = settings.System.Hotkey;
            AutoStartCheck.IsChecked = settings.System.AutoStartWithWindows;

            CpuThresholdBox.Text = settings.System.CpuAlertThresholdPercent.ToString();
            RamThresholdBox.Text = settings.System.RamAlertThresholdPercent.ToString();
            SustainedSecondsBox.Text = settings.System.SustainedAlertSeconds.ToString();

            ExemptAppsBox.Text = string.Join(", ", settings.System.AlertExemptApps);
            ClipboardMaxBox.Text = settings.Clipboard.MaxItems.ToString();
            CargoTempDirBox.Text = settings.CargoBay.TempZipDirectory;
        }

        private void OnThemeSelectClick(object sender, RoutedEventArgs e)
        {
            string? tag = (sender as FrameworkElement)?.Tag?.ToString();

            if (Enum.TryParse<ThemeType>(tag, ignoreCase: true, out ThemeType parsed))
            {
                _selectedTheme = parsed;
                ActiveThemeText.Text = $"ACTIVE: {_selectedTheme.ToString().ToUpperInvariant()}";
                TactileUiHelper.HighlightButtonByTag(ThemeButtonsPanel, _selectedTheme.ToString());
                _themeService?.ApplyTheme(_selectedTheme);
            }
        }

        private void OnOpacitySliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (OpacityValueText is not null)
                OpacityValueText.Text = $"{(int)Math.Round(e.NewValue * 100)}%";
        }

        private void OnSelectFetchedModelClick(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is string modelName)
            {
                OllamaModelBox.Text = modelName;
                SettingsStatusText.Text = $"SELECTED MODEL: {modelName}";
            }
        }

        private void OnBrowseTempDirClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog { Title = "Select Cargo Bay Temp Directory" };
            if (dialog.ShowDialog() == true)
                CargoTempDirBox.Text = dialog.FolderName;
        }

        private void OnResetDefaultsClick(object sender, RoutedEventArgs e)
        {
            var defaults = new AppSettings();
            LoadFromSettings(defaults);
            _themeService?.ApplyTheme(defaults.Appearance.CurrentTheme);
            SettingsStatusText.Text = "DEFAULTS LOADED (CLICK SAVE TO PERSIST)";
        }

        private async void OnSaveSettingsClick(object sender, RoutedEventArgs e)
        {
            if (_settingsService is null) return;

            int cpuPercent = int.TryParse(CpuThresholdBox.Text, out int cpuValue)
                ? cpuValue
                : AppConstants.SettingsDefaults.DefaultCpuAlertPercent;

            int ramPercent = int.TryParse(RamThresholdBox.Text, out int ramValue)
                ? ramValue
                : AppConstants.SettingsDefaults.DefaultRamAlertPercent;

            int sustainSec = int.TryParse(SustainedSecondsBox.Text, out int sustainValue)
                ? sustainValue
                : AppConstants.SettingsDefaults.DefaultSustainedSeconds;

            int maxClip = int.TryParse(ClipboardMaxBox.Text, out int maxClipValue)
                ? maxClipValue
                : AppConstants.SettingsDefaults.DefaultClipboardItems;

            List<string> exemptList = ExemptAppsBox.Text.Split(',',
                StringSplitOptions.RemoveEmptyEntries
                | StringSplitOptions.TrimEntries).ToList();

            var updated = new AppSettings
            {
                UserName = UserNameBox.Text.Trim(),
                AiTone = AiToneBox.Text.Trim(),
                Ollama = new OllamaSettings
                {
                    BaseUrl = OllamaUrlBox.Text.Trim(),
                    ModelName = OllamaModelBox.Text.Trim(),
                },
                Appearance = new AppearanceSettings
                {
                    CurrentTheme = _selectedTheme,
                    WindowOpacity = OpacitySlider.Value,
                    EnableMechanicalSounds = MechSoundCheck.IsChecked == true
                },
                System = new SystemSettings
                {
                    Hotkey = HotkeyBox.Text.Trim(),
                    AutoStartWithWindows = AutoStartCheck.IsChecked == true,
                    CpuAlertThresholdPercent = cpuPercent,
                    RamAlertThresholdPercent = ramPercent,
                    SustainedAlertSeconds = sustainSec,
                    AlertExemptApps = exemptList
                },
                Clipboard = new ClipboardSettings { MaxItems = maxClip },
                CargoBay = new CargoBaySettings { TempZipDirectory = CargoTempDirBox.Text.Trim() }
            };

            await _settingsService.SaveAsync(updated);

            LoadFromSettings(_settingsService.CurrentSettings);
            SettingsStatusText.Text = "SETTINGS SAVED & APPLIED";
        }

        private async void OnFetchModelsClick(object sender, RoutedEventArgs e)
        {
            if (_settingsService is null) return;

            SettingsStatusText.Text = "SCANNING OLLAMA/API/TAGS...";

            IReadOnlyList<string> models = await _settingsService.FetchOllamaModelsAsync(OllamaUrlBox.Text);

            OllamaModelsItemsControl.ItemsSource = models;
            if (models.Count > 0)
            {
                if (string.IsNullOrWhiteSpace(OllamaModelBox.Text))
                {
                    OllamaModelBox.Text = models[0];
                }
                SettingsStatusText.Text = $"FOUND: {models.Count} MODEL(s)";
            }
            else
                SettingsStatusText.Text = "NO MODELS FOUND OR OLLAMA OFFLINE";
        }
    }
}