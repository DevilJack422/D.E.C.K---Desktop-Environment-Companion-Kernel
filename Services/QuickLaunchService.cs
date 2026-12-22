using System;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using DECK.Constants;
using DECK.Models;
using DECK.Services;

namespace DECK.Services;

public sealed class QuickLaunchService : DisposableServiceBase, IQuickLaunchService
{
    private readonly List<QuickLaunchItem> _items = new();
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private readonly string _dataFilePath = Path.Combine(
        AppContext.BaseDirectory, 
        AppConstants.Paths.DataDirectoryName,
        AppConstants.Paths.QuickLaunchFileName);

    private const string NullFolderErrorMessage = "FOLDER NOT FOUND";
    private const string NullFileErrorMessage = "TARGET FILE NOT FOUND";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public event EventHandler? ItemChanged;

    public IReadOnlyList<QuickLaunchItem> GetAll()
    {
        return _items.ToList();
    }

    public IReadOnlyList<QuickLaunchItem> Query(string? searchText, QuickLaunchItemType? filterType)
    {
        IEnumerable<QuickLaunchItem> query = _items;

        if (filterType.HasValue)
            query = query.Where(x => x.ItemType == filterType.Value);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            query = query.Where(x =>
                x.DisplayName.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                x.TargetPath.Contains(searchText, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    public IReadOnlyList<QuickLaunchItem> GetApprovedApps() => _items.Where(x => x.ItemType == QuickLaunchItemType.App).ToList();

    public async Task LoadAsync()
    {
        await _ioLock.WaitAsync();

        try
        {
            string? directoryPath = Path.GetDirectoryName(_dataFilePath);
            if (!string.IsNullOrWhiteSpace(directoryPath))
                Directory.CreateDirectory(directoryPath);

            if (!File.Exists(_dataFilePath))
            {
                _items.Clear();
                await SaveItemsCoreAsync();
            }
            else
            {
                string json = await File.ReadAllTextAsync(_dataFilePath);
                List<QuickLaunchItem>? loadedItems;

                try
                {
                    loadedItems = JsonSerializer.Deserialize<List<QuickLaunchItem>>(json, JsonOptions);
                }
                catch (JsonException)
                {
                    loadedItems = null; // Json File got an syntax error -> rollback to null, not crash app
                }

                _items.Clear();
                if (loadedItems is not null)
                    _items.AddRange(loadedItems);
            }
        }
        finally
        {
            _ioLock.Release();
        }

        ItemChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task AddOrUpdateAsync(QuickLaunchItem item)
    {
        if (item is null ||
            string.IsNullOrWhiteSpace(item.DisplayName) ||
            string.IsNullOrWhiteSpace(item.TargetPath)) return;

        if (string.IsNullOrWhiteSpace(item.Id))
            item.Id = Guid.NewGuid().ToString("N");

        await _ioLock.WaitAsync();
        try
        {
            int index = _items.FindIndex(x => x.Id == item.Id);
            if (index >= 0)
                _items[index] = item;
            else
                _items.Add(item);

            await SaveItemsCoreAsync();
        }
        finally
        {
            _ioLock.Release();
        }

        ItemChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;

        bool deleted = false;
        await _ioLock.WaitAsync();
        try
        {
            if (_items.RemoveAll(x => x.Id == id) > 0)
            {
                await SaveItemsCoreAsync();
                deleted = true;
            }
        }
        finally
        {
            _ioLock.Release();
        }

        if (deleted)
            ItemChanged?.Invoke(this, EventArgs.Empty);

        return deleted;
    }

    public bool TryLaunch(QuickLaunchItem item, out string errorMessage)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.TargetPath))
        {
            errorMessage = "ITEM NOT FOUND";
            return false;
        }

        if (item.ItemType == QuickLaunchItemType.Folder && !Directory.Exists(item.TargetPath))
        {
            errorMessage = NullFolderErrorMessage;
            return false;
        }

        bool isFullPath = item.TargetPath.Contains('\\') || item.TargetPath.Contains('/');
        if (item.ItemType != QuickLaunchItemType.Folder && !File.Exists(item.TargetPath) && isFullPath)
        {
            errorMessage = NullFileErrorMessage;
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo 
            { 
                FileName = item.TargetPath, 
                UseShellExecute = true
            });
            errorMessage = string.Empty;
            
            return true;
        }
        catch (Exception e)
        {
            errorMessage = e.Message;
            return false;
        }
    }

    private Task SaveItemsCoreAsync()
    {
        string json = JsonSerializer.Serialize(_items, JsonOptions);
        return File.WriteAllTextAsync(_dataFilePath, json);
    }

    protected override void OnDisposeManaged()
    {
        _ioLock.Dispose();
        base.OnDisposeManaged();
    }
}
