using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using DECK.Constants;
using DECK.Models;
using Microsoft.Extensions.Configuration;

namespace DECK.Services
{
    public sealed class ConfigurationService : DisposableServiceBase, IConfigurationService
    {
        private const int MinAlertPercent = 10;
        private const int MaxAlertPercent = 99;

        private readonly string _settingFilePath;
        private readonly SemaphoreSlim _syncLock = new(1, 1);
        private readonly JsonSerializerOptions _jsonOptions;

        public AppSettings CurrentSettings { get; private set; }

        public event EventHandler<AppSettings>? SettingsChanged;

        public ConfigurationService()
        {
            _settingFilePath = Path.Combine(AppContext.BaseDirectory, AppConstants.Configurations.AppSettingsFileName);
            CurrentSettings = new AppSettings();
            _jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            _jsonOptions.Converters.Add(new JsonStringEnumConverter());
        }

        public async Task LoadAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            await _syncLock.WaitAsync(cancellationToken);

            try
            {
                if (!File.Exists(_settingFilePath))
                {
                    var defaultSettings = new AppSettings();
                    await WriteSettingsToFileAsync(defaultSettings, cancellationToken);
                    CurrentSettings = defaultSettings;
                    return;
                }
                else
                {
                    var loadedSettings = new AppSettings();
                    var config = new ConfigurationBuilder()
                        .SetBasePath(AppContext.BaseDirectory)
                        .AddJsonFile(AppConstants.Configurations.AppSettingsFileName, optional: false, reloadOnChange: false)
                        .Build();

                    config.Bind(loadedSettings);
                    NormalizeSettings(loadedSettings);
                    CurrentSettings = loadedSettings;
                }
            }
            finally
            {
                _syncLock.Release();
            }
        }

        public async Task SaveAsync(AppSettings newSettings, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(newSettings);
            await _syncLock.WaitAsync(cancellationToken);

            try
            {
                NormalizeSettings(newSettings);
                await WriteSettingsToFileAsync(newSettings, cancellationToken);
                CurrentSettings = newSettings;
            }
            finally
            {
                _syncLock.Release();
            }

            SettingsChanged?.Invoke(this, CurrentSettings);
        }

        private static void NormalizeSettings(AppSettings settings)
        {
            settings.WindowOpacity = Math.Clamp(settings.WindowOpacity, AppConstants.Settings.MinOpacity, AppConstants.Settings.MaxOpacity);
            settings.CpuAlertThresholdPercent = Math.Clamp(settings.CpuAlertThresholdPercent, MinAlertPercent, MaxAlertPercent);
            settings.RamAlertThresholdPercent = Math.Clamp(settings.RamAlertThresholdPercent, MinAlertPercent, MaxAlertPercent);

            if (string.IsNullOrWhiteSpace(settings.OllamaBaseUrl))
                settings.OllamaBaseUrl = AppConstants.Settings.DefaultOllamaBaseUrl;
        }

        private async Task WriteSettingsToFileAsync(AppSettings settings, CancellationToken cancellationToken)
        {
            var json = JsonSerializer.Serialize(settings, _jsonOptions);
            await File.WriteAllTextAsync(_settingFilePath, json, cancellationToken);
        }

        protected override void Dispose(bool disposing)
        {
            if (IsDisposed) return;
            if (disposing)
                _syncLock.Dispose();
            base.Dispose(disposing);
        }
    }
}