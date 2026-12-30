using System.Runtime.InteropServices;
using DECK.Constants;
using DECK.Models;

namespace DECK.Services
{
    public sealed class SystemMonitorService : DisposableServiceBase, ISystemMonitorService
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(
            out ulong lpIdleTime,
            out ulong lpKernelTime,
            out ulong lpUserTime);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private CancellationTokenSource? _cts;
        private DateTime _prevNetSampleUtc = DateTime.MinValue;
        private volatile bool _fastMode = false;
        private ulong _prevIdleTicks;
        private ulong _prevTotalTicks;
        private long _prevBytesSent = -1;
        private long _prevBytesReceived = -1;
        private long _cachedStorageUsed;
        private long _cachedStorageTotal = 1;
        private int _tickCounter;
        private string _cachedDriveName = "C:";

        private const double MaxPercent = 100.0;
        private const double MinPercent = 0.0;

        private readonly List<System.Diagnostics.PerformanceCounter> _gpuCounters = new();

        public SystemMetricsSnapshot LatestSnapshot { get; private set; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, "C:");
        public event EventHandler<SystemMetricsSnapshot>? MetricsUpdated;

        public void Start()
        {
            if (_cts is not null) return;
            _cts = new CancellationTokenSource();

            _ = Task.Run(() => MonitorLoopAsync(_cts.Token));
        }

        public void SetFastMode(bool enable)
        {
            _fastMode = enable;
        }

        private async Task MonitorLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                SystemMetricsSnapshot snapshot = SampleMetric();
                LatestSnapshot = snapshot;

                MetricsUpdated?.Invoke(this, snapshot);

                int delayMs = _fastMode
                    ? AppConstants.SystemMonitor.FastPollIntervalMs
                    : AppConstants.SystemMonitor.BackgroundPollIntervalMs;

                try
                {
                    await Task.Delay(delayMs, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private SystemMetricsSnapshot SampleMetric()
        {
            double cpu = ReadCpuPercent();
            (double ramPercent, long ramUsed, long ramTotal) = ReadMemoryStatus();
            double gpu = ReadGpuPercent();
            (double netUp, double netDown) = ReadNetworkSpeed();
            RefreshStorageIfNeeded();
            double storagePercent = Math.Clamp(
                (double)_cachedStorageUsed / _cachedStorageTotal * MaxPercent,
                MinPercent,
                MaxPercent);
            _tickCounter++;

            return new SystemMetricsSnapshot(cpu, ramPercent, gpu,
                netUp, netDown, storagePercent,
                ramUsed, ramTotal, _cachedStorageUsed,
                _cachedStorageTotal, _cachedDriveName);
        }

        protected override void OnDisposeManaged()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            foreach (var gpu in _gpuCounters)
            {
                gpu.Dispose();
            }
            _gpuCounters.Clear();

            base.OnDisposeManaged();
        }

        private double ReadCpuPercent()
        {
            if (!GetSystemTimes(out ulong idle, out ulong kernel, out ulong user))
                return 0.0;

            ulong total = kernel + user;

            if (_prevTotalTicks == 0)
            {
                _prevIdleTicks = idle;
                _prevTotalTicks = total;

                return 0.0;
            }

            ulong totalDiff = total - _prevTotalTicks;
            ulong idleDiff = idle - _prevIdleTicks;

            _prevTotalTicks = total;
            _prevIdleTicks = idle;

            if (totalDiff == 0) return 0.0;

            return Math.Clamp((1.0 - (double)idleDiff / totalDiff) * MaxPercent, MinPercent, MaxPercent);
        }

        private (double Percent, long UsedBytes, long TotalBytes) ReadMemoryStatus()
        {
            var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };

            if (!GlobalMemoryStatusEx(ref mem)) return (MinPercent, 0L, 1L);

            long total = (long)mem.ullTotalPhys;
            long used = Math.Max(0L, total - (long)mem.ullAvailPhys);

            double percent = Math.Clamp((double)mem.dwMemoryLoad, MinPercent, MaxPercent);

            return (percent, used, Math.Max(1L, total));
        }

        private double ReadGpuPercent()
        {
            try
            {
                if (_tickCounter % AppConstants.SystemMonitor.GpuCounterRefreshTicks == 0)
                    RefreshGpuCounters();

                double sum = 0.0;

                foreach (var counter in _gpuCounters)
                {
                    try { sum += counter.NextValue(); } catch { }
                }

                return Math.Clamp(sum, MinPercent, MaxPercent);
            }
            catch (Exception)
            {
                return MinPercent;
            }
        }

        private void RefreshGpuCounters()
        {
            foreach (var counter in _gpuCounters)
            {
                counter.Dispose();
            }
            _gpuCounters.Clear();

            if (!System.Diagnostics.PerformanceCounterCategory.Exists("GPU Engine")) return;

            var category = new System.Diagnostics.PerformanceCounterCategory("GPU Engine");
            foreach (string instanceName in category.GetInstanceNames())
            {
                if (instanceName.EndsWith("engtype_3D", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var counter = new System.Diagnostics.PerformanceCounter(
                            "GPU Engine",
                            "Utilization Percentage",
                            instanceName,
                            readOnly: true);

                        _gpuCounters.Add(counter);
                        counter.NextValue();
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                }
            }
        }

        private (double UpBytesPerSec, double DownBytesPerSec) ReadNetworkSpeed()
        {
            try
            {
                long sent = 0;
                long received = 0;
                DateTime nowUtc = DateTime.UtcNow;

                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up ||
                        ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel)
                        continue;

                    var stats = ni.GetIPStatistics();
                    sent += stats.BytesSent;
                    received += stats.BytesReceived;
                }

                double up = 0.0;
                double down = 0.0;

                if (_prevBytesSent >= 0)
                {
                    double elapsedSec = (nowUtc - _prevNetSampleUtc).TotalSeconds;
                    if (elapsedSec > 0.1)
                    {
                        up = Math.Max(0.0, (sent - _prevBytesSent) / elapsedSec);
                        down = Math.Max(0.0, (received - _prevBytesReceived) / elapsedSec);
                    }
                }

                _prevBytesSent = sent;
                _prevBytesReceived = received;
                _prevNetSampleUtc = nowUtc;

                return (up, down);
            }
            catch (Exception)
            {
                return (0.0, 0.0);
            }
        }

        private void RefreshStorageIfNeeded()
        {
            if (_tickCounter % AppConstants.SystemMonitor.StorageRefreshTicks != 0)
                return;

            try
            {
                string root = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";

                var drive = new DriveInfo(root);
                if (drive.IsReady)
                {
                    _cachedDriveName = drive.Name.TrimEnd('\\');
                    _cachedStorageTotal = Math.Max(1L, drive.TotalSize);
                    _cachedStorageUsed = Math.Max(0L, _cachedStorageTotal - drive.AvailableFreeSpace);
                }
            }
            catch (Exception)
            {
                return;
            }
        }
    }
}