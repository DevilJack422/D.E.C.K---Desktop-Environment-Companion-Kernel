using System.Windows;
using System.Windows.Controls;
using DECK.Models;
using DECK.Services;
using Microsoft.Win32;

namespace DECK.Views.Controls
{
    public partial class QuickLaunchView : UserControl
    {
        private IQuickLaunchService? _quickLaunchService;
        private QuickLaunchItemType? _activeFilter;
        private QuickLaunchItemType _editorItemType = QuickLaunchItemType.App;
        private string? _editingId = null;

        public QuickLaunchView()
        {
            InitializeComponent();
        }

        public void Initialize(IQuickLaunchService service)
        {
            _quickLaunchService = service;
            _quickLaunchService.ItemChanged += OnItemChanged;

            RefreshList();
            UpdateEditorTypeVisuals();
        }

        public void RefreshList()
        {
            if (_quickLaunchService is null) return;

            IReadOnlyList<QuickLaunchItem> filter = _quickLaunchService.Query(SearchBox.Text, _activeFilter);
            ItemsListControl.ItemsSource = filter;

            CountText.Text = $"{filter.Count} ITEMS";

            TactileUiHelper.HighlightButtonByTag(FilterButtonPanel, _activeFilter?.ToString() ?? "ALL");
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshList();
        }

        private void OnFilterButtonClick(object sender, RoutedEventArgs e)
        {
            string? tag = (sender as FrameworkElement)?.Tag?.ToString();

            _activeFilter = tag switch
            {
                "App" => QuickLaunchItemType.App,
                "File" => QuickLaunchItemType.File,
                "Folder" => QuickLaunchItemType.Folder,
                _ => null
            };

            FilterStatusText.Text = _activeFilter.HasValue
                ? $"FILTER: {_activeFilter.Value.ToString().ToUpperInvariant()}"
                : "FILTER: ALL";

            RefreshList();
        }

        private void OnEditorTypeButtonClick(object sender, RoutedEventArgs e)
        {
            string? tag = (sender as FrameworkElement)?.Tag?.ToString();

            if (Enum.TryParse<QuickLaunchItemType>(tag, ignoreCase: true, out QuickLaunchItemType parsed))
            {
                _editorItemType = parsed;
                UpdateEditorTypeVisuals();
            }
        }

        private void OnBrowseFileClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Title = "Select Application or File" };

            if (dialog.ShowDialog() == true)
            {
                TargetPathBox.Text = dialog.FileName;

                if (string.IsNullOrWhiteSpace(DisplayNameBox.Text))
                    DisplayNameBox.Text = Path.GetFileNameWithoutExtension(dialog.FileName);

                string ext = Path.GetExtension(dialog.FileName);
                if (ext.Equals(".bat", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".exe", StringComparison.OrdinalIgnoreCase))
                    _editorItemType = QuickLaunchItemType.App;
                else
                    _editorItemType = QuickLaunchItemType.File;

                UpdateEditorTypeVisuals();
            }
        }

        private void OnBrowseFolderClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog { Title = "Select Folder" };

            if (dialog.ShowDialog() == true)
            {
                TargetPathBox.Text = dialog.FolderName;

                if (string.IsNullOrWhiteSpace(DisplayNameBox.Text))
                    DisplayNameBox.Text = Path.GetFileName(dialog.FolderName.TrimEnd('\\', '/'));

                _editorItemType = QuickLaunchItemType.Folder;

                UpdateEditorTypeVisuals();
            }
        }

        private async void OnSaveItemClick(object sender, RoutedEventArgs e)
        {
            if (_quickLaunchService is null) return;

            if (string.IsNullOrWhiteSpace(DisplayNameBox.Text) || string.IsNullOrWhiteSpace(TargetPathBox.Text))
            {
                StatusMessageText.Text = "ERROR: NAME & PATH REQUIRED";
                return;
            }

            var item = new QuickLaunchItem
            {
                Id = _editingId ?? Guid.NewGuid().ToString("N"),
                DisplayName = DisplayNameBox.Text.Trim(),
                TargetPath = TargetPathBox.Text.Trim(),
                ItemType = _editorItemType
            };

            await _quickLaunchService.AddOrUpdateAsync(item);

            ResetEditorForm();
            StatusMessageText.Text = "SAVED TO QUICKLAUNCH";
        }

        private void OnClearFormClick(object sender, RoutedEventArgs e)
        {
            ResetEditorForm();
        }

        private void OnLaunchItemClick(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is QuickLaunchItem item && _quickLaunchService is not null)
            {
                bool ok = _quickLaunchService.TryLaunch(item, out string err);
                StatusMessageText.Text = ok ? $"LAUNCHED: {item.DisplayName}" : $"LAUNCH FAILED: {err}";
            }
        }

        private void OnEditItemClick(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is QuickLaunchItem item)
            {
                _editingId = item.Id;
                DisplayNameBox.Text = item.DisplayName;
                TargetPathBox.Text = item.TargetPath;
                _editorItemType = item.ItemType;

                UpdateEditorTypeVisuals();
                StatusMessageText.Text = $"EDITING: {item.DisplayName}";
            }
        }

        private async void OnDeleteItemClick(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is QuickLaunchItem item && _quickLaunchService is not null)
            {
                await _quickLaunchService.DeleteAsync(item.Id);
                StatusMessageText.Text = $"DELETED: {item.DisplayName}";
            }
        }

        private void OnItemChanged(object? sender, EventArgs e)
        {
            Dispatcher.InvokeAsync(RefreshList);
        }

        private void UpdateEditorTypeVisuals()
        {
            EditorTypeText.Text = $"TYPE: {_editorItemType.ToString().ToUpperInvariant()}";
            TactileUiHelper.HighlightButtonByTag(EditorTypeButtonPanel, _editorItemType.ToString());
        }

        private void ResetEditorForm()
        {
            _editingId = null;
            DisplayNameBox.Text = string.Empty;
            TargetPathBox.Text = string.Empty;
            _editorItemType = QuickLaunchItemType.App;

            UpdateEditorTypeVisuals();
            StatusMessageText.Text = "READY";
        }
    }
}