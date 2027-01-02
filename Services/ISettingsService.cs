using System.Windows.Input;
using DECK.Models;

namespace DECK.Services
{
    public interface ISettingsService : IDisposable
    {
        public AppSettings CurrentSettings { get; }
        public event EventHandler<AppSettings>? SettingsChanged;
        
        public AppSettings LoadSettings();
        public Task SaveAsync(AppSettings settings);
        public Task<IReadOnlyList<string>> FetchOllamaModelsAsync(string baseUrl, CancellationToken cancellationToken = default);
        public bool TryParseHotkey(string hotkeyText, out ModifierKeys modifiers, out Key key);
    }
}