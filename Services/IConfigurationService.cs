using DECK.Models;

namespace DECK.Services
{
    public interface IConfigurationService
    {
        AppSettings CurrentSettings { get; }
        event EventHandler<AppSettings>? SettingsChanged;

        Task LoadAsync(CancellationToken cancellationToken = default);
        Task SaveAsync(AppSettings newSettings, CancellationToken cancellationToken = default);
    }
}