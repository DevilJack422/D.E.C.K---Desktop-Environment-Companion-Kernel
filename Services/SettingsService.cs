using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Input;
using DECK.Constants;
using DECK.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Win32;

namespace DECK.Services
{
    public sealed class SettingsService : DisposableServiceBase, ISettingsService
    {
        public AppSettings CurrentSettings { get; private set; } = new();
        public event EventHandler<AppSettings>? SettingsChanged;

        private readonly string _settingsFilePath = Path.Combine(AppContext.BaseDirectory, AppConstants.Paths.AppSettingsFileName);
        private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(AppConstants.Ollama.TagsTimeoutSeconds) };
        private readonly SemaphoreSlim _saveLock = new(1, 1);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public AppSettings LoadSettings()
        {
            AppSettings loaded = new();
            IConfigurationRoot config;

            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    config = new ConfigurationBuilder()
                        .SetBasePath(AppContext.BaseDirectory)
                        .AddJsonFile(AppConstants.Paths.AppSettingsFileName, optional: true, reloadOnChange: false)
                        .Build();
                    
                    config.GetSection(AppConstants.SettingsDefaults.SectionName).Bind(loaded);
                }

            }
            catch (Exception)
            {
                loaded = new AppSettings();
            }

            SanitizeSettings(loaded);

            CurrentSettings = loaded;
            return CurrentSettings;
        }

        public bool TryParseHotkey(string hotkeyText, out ModifierKeys modifiers, out Key key)
        {
            modifiers = ModifierKeys.None;
            key = Key.None;

            if (string.IsNullOrWhiteSpace(hotkeyText)) return false;

            var tokens = hotkeyText.Split("+", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var token in tokens)
            {
                switch (token.ToUpperInvariant())
                {
                    case "ALT":
                        modifiers |= ModifierKeys.Alt;
                        break;

                    case "CTRL":
                    case "CONTROL":
                        modifiers |= ModifierKeys.Control;
                        break;

                    case "SHIFT":
                        modifiers |= ModifierKeys.Shift;
                        break;

                    case "WIN":
                    case "WINDOWS":
                        modifiers |= ModifierKeys.Windows;
                        break;

                    default:
                        Enum.TryParse<Key>(token, ignoreCase: true, out key);
                        break;
                }
            }

            return modifiers != ModifierKeys.None && key != Key.None;
        }

        public async Task SaveAsync(AppSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            SanitizeSettings(settings);
            
            Dictionary<string, AppSettings> wrapper = new()
            {
                [AppConstants.SettingsDefaults.SectionName] = settings
            };            
            string json = JsonSerializer.Serialize(wrapper, JsonOptions);

            await _saveLock.WaitAsync();
            try
            {
                await File.WriteAllTextAsync(_settingsFilePath, json);
                ApplyAutoStartRegistry(settings.System.AutoStartWithWindows);
                CurrentSettings = settings;
            }
            finally
            {
                _saveLock.Release();
            }

            SettingsChanged?.Invoke(this, settings);
        }

        public async Task<IReadOnlyList<string>> FetchOllamaModelsAsync(string baseUrl, CancellationToken cancellationToken = default)
        {
            string cleanUrl = (string.IsNullOrWhiteSpace(baseUrl)
                ? AppConstants.SettingsDefaults.DefaultOllamaUrl
                : baseUrl).Trim().TrimEnd('/');
            string endpoint = cleanUrl + AppConstants.Ollama.TagsEndpointPath;
            List<string> models = new();

            try
            {
                using HttpResponseMessage response = await _httpClient.GetAsync(endpoint, cancellationToken);
                if (!response.IsSuccessStatusCode) return Array.Empty<string>();

                await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);

                using JsonDocument doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                if (doc.RootElement.TryGetProperty("models", out JsonElement modelsElement)
                    && modelsElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in modelsElement.EnumerateArray())
                    {
                        if (item.TryGetProperty("name", out JsonElement nameProp)
                            && nameProp.GetString() is string modelName
                            && !string.IsNullOrWhiteSpace(modelName))
                        {
                            models.Add(modelName);
                        }
                    }
                }

                return models;
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
            {
                return Array.Empty<string>();
            }
        }

        private static void SanitizeSettings(AppSettings settings)
        {
            settings.Ollama ??= new();
            settings.Appearance ??= new();
            settings.System ??= new();
            settings.System.AlertExemptApps ??= new();
            settings.Clipboard ??= new();
            settings.CargoBay ??= new();

            if (string.IsNullOrWhiteSpace(settings.UserName))
                settings.UserName = AppConstants.SettingsDefaults.DefaultUserName;

            if (string.IsNullOrWhiteSpace(settings.Ollama.BaseUrl))
                settings.Ollama.BaseUrl = AppConstants.SettingsDefaults.DefaultOllamaUrl;

            if (string.IsNullOrWhiteSpace(settings.System.Hotkey))
                settings.System.Hotkey = AppConstants.SettingsDefaults.DefaultHotkey;

            if (string.IsNullOrWhiteSpace(settings.CargoBay.TempZipDirectory))
                settings.CargoBay.TempZipDirectory = AppConstants.Paths.DefaultCargoTempDir;

            if (string.IsNullOrWhiteSpace(settings.AiTone))
                settings.AiTone = AppConstants.SettingsDefaults.DefaultAiTone;

            settings.Appearance.WindowOpacity = Math.Clamp(settings.Appearance.WindowOpacity,
                AppConstants.SettingsDefaults.MinOpacity,
                AppConstants.SettingsDefaults.MaxOpacity);

            settings.System.CpuAlertThresholdPercent = Math.Clamp(settings.System.CpuAlertThresholdPercent,
                AppConstants.SettingsDefaults.MinAlertPercent,
                AppConstants.SettingsDefaults.MaxAlertPercent);

            settings.System.RamAlertThresholdPercent = Math.Clamp(settings.System.RamAlertThresholdPercent,
                AppConstants.SettingsDefaults.MinAlertPercent,
                AppConstants.SettingsDefaults.MaxAlertPercent);

            settings.System.SustainedAlertSeconds = Math.Clamp(settings.System.SustainedAlertSeconds,
                AppConstants.SettingsDefaults.MinSustainedSeconds,
                AppConstants.SettingsDefaults.MaxSustainedSeconds);

            settings.Clipboard.MaxItems = Math.Clamp(settings.Clipboard.MaxItems,
                AppConstants.SettingsDefaults.MinClipboardItems,
                AppConstants.SettingsDefaults.MaxClipboardItems);
        }

        private static void ApplyAutoStartRegistry(bool enable)
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(AppConstants.Paths.WindowsRunRegistryPath, writable: true);
                if (key is null) return;

                if (enable && !string.IsNullOrWhiteSpace(Environment.ProcessPath))
                    key.SetValue(AppConstants.Paths.RegistryAppName, $"\"{Environment.ProcessPath}\"");
                else
                    key.DeleteValue(AppConstants.Paths.RegistryAppName, throwOnMissingValue: false);
            }
            catch (SystemException)
            {
                return;
            }
        }

        protected override void OnDisposeManaged()
        {
            _httpClient.Dispose();
            _saveLock.Dispose();
            base.OnDisposeManaged();
        }
    }
}