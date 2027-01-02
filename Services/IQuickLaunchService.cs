using DECK.Models;

namespace DECK.Services
{
    public interface IQuickLaunchService : IDisposable
    {
        public event EventHandler? ItemChanged;

        public IReadOnlyList<QuickLaunchItem> GetAll();
        public IReadOnlyList<QuickLaunchItem> Query(string? searchText, QuickLaunchItemType? filterType);
        public IReadOnlyList<QuickLaunchItem> GetApprovedApps();
        public Task LoadAsync();
        public Task AddOrUpdateAsync(QuickLaunchItem item);
        public Task<bool> DeleteAsync(string id);
        public bool TryLaunch(QuickLaunchItem item, out string errorMessage);
    }
}