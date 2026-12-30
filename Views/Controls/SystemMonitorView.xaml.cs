using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DECK.Constants;
using DECK.Models;
using DECK.Services;

namespace DECK.Views.Controls
{
    public partial class SystemMonitorView : UserControl
    {
        private ISystemMonitorService? _monitorService;
        private IProcessInspectorService? _inspectorService;
        private ISettingsService? _settingsService;

        private const double FullPercent = 100.0;
        private const double NormalColorPercent = 0.0;
        private const double GpuCriticalPercent = 90.0;
        private const double StorageCriticalPercent = 92.0;

        public SystemMonitorView()
        {
            InitializeComponent();
        }

        public void Initialize(ISystemMonitorService monitorService, IProcessInspectorService inspectorService, ISettingsService settingsService)
        {
            _monitorService = monitorService;
            _monitorService.MetricsUpdated += OnMetricsUpdated;

            _inspectorService = inspectorService;
            _inspectorService.TopProcessesUpdated += OnTopProcessesUpdated;

            _settingsService = settingsService;

            RenderMetrics(_monitorService.LatestSnapshot);
            TopProcessesItemsControl.ItemsSource = _inspectorService.LatestTopProcesses;
        }

        private void OnMetricsUpdated(object? sender, SystemMetricsSnapshot snapshot)
        {
            if (!IsVisible) return;
            Dispatcher.InvokeAsync(() => RenderMetrics(snapshot));
        }

        private void OnTopProcessesUpdated(object? sender, IReadOnlyList<ProcessGroupSummary> list)
        {
            Dispatcher.InvokeAsync(() =>
            {
                TopProcessesItemsControl.ItemsSource = list;
                LastScanText.Text = $"UPDATED {DateTime.Now:HH:mm:ss}";
            });
        }

        private void RenderMetrics(SystemMetricsSnapshot snapshot)
        {
            SystemSettings? sys = _settingsService?.CurrentSettings.System;
            int cpuCrit = sys?.CpuAlertThresholdPercent ?? AppConstants.SettingsDefaults.DefaultCpuAlertPercent;
            int ramCrit = sys?.RamAlertThresholdPercent ?? AppConstants.SettingsDefaults.DefaultRamAlertPercent;

            CpuValueText.Text = $"{snapshot.CpuPercent:F1}%";
            UpdateLedBar(CpuBarScale, CpuBarFill, snapshot.CpuPercent / FullPercent, snapshot.CpuPercent, cpuCrit);

            RamValueText.Text = $"{snapshot.RamPercent:F0}% ({DataFormatHelper.FormatBytes(snapshot.RamUsedBytes)} / {DataFormatHelper.FormatBytes(snapshot.RamTotalBytes)})";
            UpdateLedBar(RamBarScale, RamBarFill, snapshot.RamPercent / FullPercent, snapshot.RamPercent, ramCrit);

            GpuValueText.Text = $"{snapshot.GpuPercent:F1}%";
            UpdateLedBar(GpuBarScale, GpuBarFill, snapshot.GpuPercent / FullPercent, snapshot.GpuPercent, GpuCriticalPercent);

            NetUpValueText.Text = DataFormatHelper.FormatSpeed(snapshot.NetUpBytesPerSec);
            UpdateLedBar(NetUpBarScale, NetUpBarFill, snapshot.NetUpBytesPerSec / AppConstants.SystemMonitor.NetBarScaleMaxBytesPerSec, NormalColorPercent, FullPercent);

            NetDownValueText.Text = DataFormatHelper.FormatSpeed(snapshot.NetDownBytesPerSec);
            UpdateLedBar(NetDownBarScale, NetDownBarFill, snapshot.NetDownBytesPerSec / AppConstants.SystemMonitor.NetBarScaleMaxBytesPerSec, NormalColorPercent, FullPercent);

            StorageLabelText.Text = $"STORAGE ({snapshot.StorageDriveName})";
            StorageValueText.Text = $"{DataFormatHelper.FormatBytes(snapshot.StorageUsedBytes)} / {DataFormatHelper.FormatBytes(snapshot.StorageTotalBytes)} ({snapshot.StorageUsedPercent:F0}%)";
            UpdateLedBar(StorageBarScale, StorageBarFill, snapshot.StorageUsedPercent / FullPercent, snapshot.StorageUsedPercent, StorageCriticalPercent);
        }

        private void UpdateLedBar(ScaleTransform scale, Rectangle fillRect, double rawRatio, double colorPercent, double criticalPercent)
        {
            scale.ScaleX = DataFormatHelper.SnapToLedSegments(rawRatio);

            string brushKey = colorPercent >= criticalPercent
                ? AppConstants.Themes.StatusErrorBrushKey
                : (colorPercent >= AppConstants.SystemMonitor.WarningLevelPercent
                ? AppConstants.Themes.StatusWarningBrushKey
                : AppConstants.Themes.AccentPrimaryBrushKey);

            if (TryFindResource(brushKey) is Brush brush)
                fillRect.Fill = brush;
        }

        private async void OnRefreshProcessesClick(object sender, RoutedEventArgs e)
        {
            if (_inspectorService is null) return;
            LastScanText.Text = "SCANNING...";
            await _inspectorService.RefreshNowAsync();
        }
    }
}